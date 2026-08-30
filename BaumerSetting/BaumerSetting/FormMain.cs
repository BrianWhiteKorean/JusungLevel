using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO.Ports;
using System.Text;
using System.Windows.Forms;

namespace BaumerSetting
{
    public partial class FormMain : Form
    {
        private const byte FunctionReadInputRegisters = 0x04;
        private const byte FunctionWriteSingleRegister = 0x06;
        private const ushort DistanceRegisterAddress = 0x00CA;
        private const ushort DistanceRegisterCount = 0x0002;
        private const ushort SlaveIdRegisterAddress = 0x044C;
        private const int DistanceResponseLength = 9;
        private const int WriteSingleRegisterResponseLength = 8;
        private const int FirstScanSlaveId = 1;
        private const int LastScanSlaveId = 6;

        private readonly List<byte> rxBuffer = new List<byte>();
        private readonly Timer readTimer = new Timer();
        private readonly Timer scanTimer = new Timer();
        private readonly Timer changeTimeoutTimer = new Timer();
        private SerialPort serialPort;
        private byte? pendingNewSlaveId;
        private byte? pendingOldSlaveId;
        private bool resumeReadAfterSlaveIdChange;
        private bool isScanningSlaveIds;
        private int nextScanSlaveId;

        public FormMain()
        {
            InitializeComponent();
            InitializePortOptions();
            InitializeBaudOptions();
            InitializeSlaveIdOptions();

            readTimer.Interval = 500;
            readTimer.Tick += ReadTimer_Tick;

            scanTimer.Interval = 500;
            scanTimer.Tick += ScanTimer_Tick;

            changeTimeoutTimer.Interval = 1500;
            changeTimeoutTimer.Tick += ChangeTimeoutTimer_Tick;

            UpdateUiState();
        }

        private void InitializePortOptions()
        {
            cbPort.Items.Clear();
            string[] portNames = SerialPort.GetPortNames();
            Array.Sort(portNames);
            cbPort.Items.AddRange(portNames);

            if (cbPort.Items.Count > 0)
            {
                cbPort.SelectedIndex = 0;
            }
        }

        private void InitializeBaudOptions()
        {
            cbBaud.Items.AddRange(new object[] { "9600", "19200", "38400", "57600", "115200" });
            cbBaud.SelectedItem = "57600";
        }

        private void InitializeSlaveIdOptions()
        {
            cbNewSlaveId.Items.Clear();

            for (int i = 1; i <= 247; i++)
            {
                cbNewSlaveId.Items.Add(i.ToString());
            }

            cbNewSlaveId.SelectedItem = "1";
        }

        private void btnOpen_Click(object sender, EventArgs e)
        {
            if (IsConnected)
            {
                Disconnect();
                return;
            }

            try
            {
                OpenSerialPort();
                StartSlaveIdScan();
            }
            catch (Exception ex)
            {
                DisposeSerialPort();
                MessageBox.Show(this, ex.Message, "Open failed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }

            UpdateUiState();
        }

        private void btnStartRead_Click(object sender, EventArgs e)
        {
            if (!IsConnected)
            {
                MessageBox.Show(this, "Open the serial port first.", "Start Read", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (isScanningSlaveIds)
            {
                MessageBox.Show(this, "Wait until Slave ID scan is finished.", "Start Read", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (!TryGetCurrentSlaveId(out _))
            {
                return;
            }

            if (readTimer.Enabled)
            {
                readTimer.Stop();
            }
            else
            {
                rxBuffer.Clear();
                txtDistance.Text = "NaN";
                readTimer.Start();
                SendDistanceRequest();
            }

            UpdateUiState();
        }

        private void btnChangeSlaveId_Click(object sender, EventArgs e)
        {
            if (!IsConnected)
            {
                MessageBox.Show(this, "Open the serial port first.", "Change Slave ID", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (isScanningSlaveIds)
            {
                MessageBox.Show(this, "Wait until Slave ID scan is finished.", "Change Slave ID", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (!TryGetCurrentSlaveId(out byte currentSlaveId) || !TryGetSelectedSlaveId(out byte newSlaveId))
            {
                return;
            }

            if (currentSlaveId == newSlaveId)
            {
                MessageBox.Show(this, "Current Slave ID and new Slave ID are the same.", "Change Slave ID", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                SendSlaveIdChangeRequest(currentSlaveId, newSlaveId);
            }
            catch (Exception ex)
            {
                ClearPendingSlaveIdChange(true);
                MessageBox.Show(this, ex.Message, "Change failed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }

            UpdateUiState();
        }

        private void ReadTimer_Tick(object sender, EventArgs e)
        {
            SendDistanceRequest();
        }

        private void ScanTimer_Tick(object sender, EventArgs e)
        {
            SendNextSlaveIdScanRequest();
        }

        private void ChangeTimeoutTimer_Tick(object sender, EventArgs e)
        {
            ClearPendingSlaveIdChange(true);
            MessageBox.Show(this, "No response for Slave ID change.", "Change Slave ID", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private void OpenSerialPort()
        {
            if (!int.TryParse(cbBaud.Text.Trim(), out int baudRate) || baudRate <= 0)
            {
                throw new InvalidOperationException("Select a valid baud rate.");
            }

            string portName = cbPort.Text.Trim();
            if (string.IsNullOrWhiteSpace(portName))
            {
                throw new InvalidOperationException("Select a COM port.");
            }

            serialPort = new SerialPort
            {
                PortName = portName,
                BaudRate = baudRate,
                DataBits = 8,
                Parity = Parity.Even,
                StopBits = StopBits.One,
                Handshake = Handshake.None,
                Encoding = Encoding.ASCII,
                ReadTimeout = 500,
                WriteTimeout = 500
            };

            serialPort.DataReceived += SerialPort_DataReceived;
            serialPort.Open();
        }

        private void StartSlaveIdScan()
        {
            readTimer.Stop();
            changeTimeoutTimer.Stop();
            pendingNewSlaveId = null;
            pendingOldSlaveId = null;
            rxBuffer.Clear();
            txtCurrentSlaveId.Text = string.Empty;
            txtDistance.Text = "NaN";
            isScanningSlaveIds = true;
            nextScanSlaveId = FirstScanSlaveId;
            SendNextSlaveIdScanRequest();
            scanTimer.Start();
        }

        private void SendNextSlaveIdScanRequest()
        {
            if (!IsConnected || !isScanningSlaveIds)
            {
                return;
            }

            if (nextScanSlaveId > LastScanSlaveId)
            {
                StopSlaveIdScan();
                MessageBox.Show(this, "No Baumer sensor responded from Slave ID 1 to 6.", "Open", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            byte slaveId = (byte)nextScanSlaveId;
            byte[] request = BuildDistanceRequest(slaveId);
            serialPort.Write(request, 0, request.Length);
            Trace.WriteLine("TX Scan " + slaveId + ": " + ToHexString(request));
            nextScanSlaveId++;
        }

        private void CompleteSlaveIdScan(byte slaveId)
        {
            StopSlaveIdScan();
            txtCurrentSlaveId.Text = slaveId.ToString();
            cbNewSlaveId.SelectedItem = txtCurrentSlaveId.Text;
            UpdateUiState();
        }

        private void StopSlaveIdScan()
        {
            scanTimer.Stop();
            isScanningSlaveIds = false;
            rxBuffer.Clear();
            UpdateUiState();
        }

        private void SendDistanceRequest()
        {
            if (!IsConnected || isScanningSlaveIds || pendingNewSlaveId != null || !TryGetCurrentSlaveId(out byte slaveId))
            {
                return;
            }

            byte[] request = BuildDistanceRequest(slaveId);
            serialPort.Write(request, 0, request.Length);
            Trace.WriteLine("TX Distance: " + ToHexString(request));
        }

        private void SendSlaveIdChangeRequest(byte currentSlaveId, byte newSlaveId)
        {
            resumeReadAfterSlaveIdChange = readTimer.Enabled;
            readTimer.Stop();
            rxBuffer.Clear();
            pendingOldSlaveId = currentSlaveId;
            pendingNewSlaveId = newSlaveId;

            byte[] request = BuildWriteSingleRegisterRequest(currentSlaveId, SlaveIdRegisterAddress, newSlaveId);
            serialPort.Write(request, 0, request.Length);
            Trace.WriteLine("TX Slave ID: " + ToHexString(request));
            changeTimeoutTimer.Stop();
            changeTimeoutTimer.Start();
        }

        private void SerialPort_DataReceived(object sender, SerialDataReceivedEventArgs e)
        {
            try
            {
                if (!IsConnected)
                {
                    return;
                }

                int length = serialPort.BytesToRead;
                byte[] buffer = new byte[length];
                int read = serialPort.Read(buffer, 0, buffer.Length);

                if (read <= 0)
                {
                    return;
                }

                if (read != buffer.Length)
                {
                    Array.Resize(ref buffer, read);
                }

                BeginInvoke(new Action(() => AddReceivedData(buffer)));
            }
            catch (ObjectDisposedException)
            {
            }
            catch (InvalidOperationException)
            {
            }
            catch (Exception ex)
            {
                try
                {
                    BeginInvoke(new Action(() => MessageBox.Show(this, ex.Message, "Receive failed", MessageBoxButtons.OK, MessageBoxIcon.Warning)));
                }
                catch (InvalidOperationException)
                {
                }
            }
        }

        private void AddReceivedData(byte[] data)
        {
            Trace.WriteLine("RX: " + ToHexString(data));
            rxBuffer.AddRange(data);
            ProcessReceivedFrames();
        }

        private void ProcessReceivedFrames()
        {
            while (rxBuffer.Count >= WriteSingleRegisterResponseLength)
            {
                int startIndex = FindResponseStart();

                if (startIndex < 0)
                {
                    TrimRxBuffer();
                    return;
                }

                if (startIndex > 0)
                {
                    rxBuffer.RemoveRange(0, startIndex);
                }

                int frameLength = GetResponseLength(rxBuffer[1]);
                if (frameLength == 0)
                {
                    rxBuffer.RemoveAt(0);
                    continue;
                }

                if (rxBuffer.Count < frameLength)
                {
                    return;
                }

                byte[] frame = rxBuffer.GetRange(0, frameLength).ToArray();

                if (!HasValidCrc(frame, frameLength))
                {
                    rxBuffer.RemoveAt(0);
                    continue;
                }

                rxBuffer.RemoveRange(0, frameLength);

                if (TryHandleSlaveIdChangeResponse(frame))
                {
                    continue;
                }

                if (frame[1] == FunctionReadInputRegisters)
                {
                    if (isScanningSlaveIds)
                    {
                        CompleteSlaveIdScan(frame[0]);
                    }

                    HandleDistanceResponse(frame);
                }
            }
        }

        private int FindResponseStart()
        {
            for (int i = 0; i < rxBuffer.Count - 1; i++)
            {
                byte slaveId = rxBuffer[i];
                byte functionCode = rxBuffer[i + 1];

                if ((functionCode == FunctionReadInputRegisters || functionCode == FunctionWriteSingleRegister)
                    && IsExpectedResponseSlaveId(slaveId))
                {
                    return i;
                }
            }

            return -1;
        }

        private bool IsExpectedResponseSlaveId(byte slaveId)
        {
            if (isScanningSlaveIds)
            {
                return slaveId >= FirstScanSlaveId && slaveId <= LastScanSlaveId;
            }

            return slaveId == GetCurrentSlaveIdOrDefault()
                || (pendingOldSlaveId != null && slaveId == pendingOldSlaveId.Value);
        }

        private void TrimRxBuffer()
        {
            while (rxBuffer.Count > 1)
            {
                rxBuffer.RemoveAt(0);
            }
        }

        private static int GetResponseLength(byte functionCode)
        {
            if (functionCode == FunctionWriteSingleRegister)
            {
                return WriteSingleRegisterResponseLength;
            }

            if (functionCode == FunctionReadInputRegisters)
            {
                return DistanceResponseLength;
            }

            return 0;
        }

        private void HandleDistanceResponse(byte[] data)
        {
            if (data.Length != DistanceResponseLength
                || data[1] != FunctionReadInputRegisters
                || data[2] != 0x04)
            {
                return;
            }

            if (!isScanningSlaveIds && data[0] != GetCurrentSlaveIdOrDefault())
            {
                return;
            }

            ushort lowRegister = (ushort)((data[3] << 8) | data[4]);
            ushort highRegister = (ushort)((data[5] << 8) | data[6]);
            float distance = ToFloat(lowRegister, highRegister);
            txtDistance.Text = float.IsNaN(distance) ? "NaN" : distance.ToString("F3");
        }

        private bool TryHandleSlaveIdChangeResponse(byte[] data)
        {
            if (pendingNewSlaveId == null
                || pendingOldSlaveId == null
                || data.Length != WriteSingleRegisterResponseLength
                || data[0] != pendingOldSlaveId.Value
                || data[1] != FunctionWriteSingleRegister
                || data[2] != (byte)(SlaveIdRegisterAddress >> 8)
                || data[3] != (byte)(SlaveIdRegisterAddress & 0xFF)
                || data[4] != 0x00
                || data[5] != pendingNewSlaveId.Value)
            {
                return false;
            }

            byte newSlaveId = pendingNewSlaveId.Value;
            txtCurrentSlaveId.Text = newSlaveId.ToString();
            cbNewSlaveId.SelectedItem = txtCurrentSlaveId.Text;
            ClearPendingSlaveIdChange(true);
            MessageBox.Show(this, "Slave ID changed.", "Change Slave ID", MessageBoxButtons.OK, MessageBoxIcon.Information);
            UpdateUiState();
            return true;
        }

        private void ClearPendingSlaveIdChange(bool restoreReadTimer)
        {
            changeTimeoutTimer.Stop();
            pendingNewSlaveId = null;
            pendingOldSlaveId = null;

            if (restoreReadTimer && IsConnected && resumeReadAfterSlaveIdChange)
            {
                readTimer.Start();
            }

            resumeReadAfterSlaveIdChange = false;
            UpdateUiState();
        }

        private bool TryGetCurrentSlaveId(out byte slaveId)
        {
            if (!byte.TryParse(txtCurrentSlaveId.Text.Trim(), out slaveId) || slaveId < 1 || slaveId > 247)
            {
                MessageBox.Show(this, "Current Slave ID is not valid. Open the port and scan the sensor first.", "Slave ID", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            return true;
        }

        private bool TryGetSelectedSlaveId(out byte slaveId)
        {
            slaveId = 0;

            if (cbNewSlaveId.SelectedItem == null || !byte.TryParse(cbNewSlaveId.SelectedItem.ToString(), out slaveId))
            {
                MessageBox.Show(this, "Select a Slave ID.", "Slave ID", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            return true;
        }

        private byte GetCurrentSlaveIdOrDefault()
        {
            return byte.TryParse(txtCurrentSlaveId.Text.Trim(), out byte slaveId) ? slaveId : (byte)0;
        }

        private void FormMain_FormClosing(object sender, FormClosingEventArgs e)
        {
            Disconnect();
            readTimer.Dispose();
            scanTimer.Dispose();
            changeTimeoutTimer.Dispose();
        }

        private void Disconnect()
        {
            readTimer.Stop();
            scanTimer.Stop();
            changeTimeoutTimer.Stop();
            isScanningSlaveIds = false;
            pendingNewSlaveId = null;
            pendingOldSlaveId = null;
            resumeReadAfterSlaveIdChange = false;
            txtDistance.Text = "NaN";
            DisposeSerialPort();
            UpdateUiState();
        }

        private void DisposeSerialPort()
        {
            if (serialPort != null)
            {
                serialPort.DataReceived -= SerialPort_DataReceived;

                if (serialPort.IsOpen)
                {
                    serialPort.Close();
                }

                serialPort.Dispose();
                serialPort = null;
            }

            rxBuffer.Clear();
        }

        private void UpdateUiState()
        {
            bool connected = IsConnected;
            bool reading = readTimer.Enabled;

            btnOpen.Text = connected ? "Close" : "Open";
            btnStartRead.Text = reading ? "Stop Read" : "Start Read";
            btnStartRead.Enabled = connected && !isScanningSlaveIds;
            btnChangeSlaveId.Enabled = connected && !isScanningSlaveIds;
            cbPort.Enabled = !connected;
            cbBaud.Enabled = !connected;
            txtCurrentSlaveId.Enabled = false;
            cbNewSlaveId.Enabled = connected && !isScanningSlaveIds;
        }

        private bool IsConnected
        {
            get { return serialPort != null && serialPort.IsOpen; }
        }

        private static byte[] BuildDistanceRequest(byte slaveId)
        {
            byte[] request = new byte[]
            {
                slaveId,
                FunctionReadInputRegisters,
                (byte)(DistanceRegisterAddress >> 8),
                (byte)(DistanceRegisterAddress & 0xFF),
                (byte)(DistanceRegisterCount >> 8),
                (byte)(DistanceRegisterCount & 0xFF),
                0x00,
                0x00
            };

            ushort crc = CalculateCrc(request, 0, request.Length - 2);
            request[request.Length - 2] = (byte)(crc & 0xFF);
            request[request.Length - 1] = (byte)(crc >> 8);
            return request;
        }

        private static byte[] BuildWriteSingleRegisterRequest(byte slaveId, ushort registerAddress, byte value)
        {
            byte[] request = new byte[]
            {
                slaveId,
                FunctionWriteSingleRegister,
                (byte)(registerAddress >> 8),
                (byte)(registerAddress & 0xFF),
                0x00,
                value,
                0x00,
                0x00
            };

            ushort crc = CalculateCrc(request, 0, request.Length - 2);
            request[request.Length - 2] = (byte)(crc & 0xFF);
            request[request.Length - 1] = (byte)(crc >> 8);
            return request;
        }

        private static bool HasValidCrc(byte[] data, int length)
        {
            if (data.Length < length)
            {
                return false;
            }

            ushort expectedCrc = CalculateCrc(data, 0, length - 2);
            ushort actualCrc = (ushort)(data[length - 2] | (data[length - 1] << 8));
            return expectedCrc == actualCrc;
        }

        private static ushort CalculateCrc(byte[] data, int offset, int count)
        {
            ushort crc = 0xFFFF;

            for (int i = offset; i < offset + count; i++)
            {
                crc ^= data[i];

                for (int bit = 0; bit < 8; bit++)
                {
                    if ((crc & 0x0001) != 0)
                    {
                        crc = (ushort)((crc >> 1) ^ 0xA001);
                    }
                    else
                    {
                        crc >>= 1;
                    }
                }
            }

            return crc;
        }

        private static float ToFloat(ushort lowRegister, ushort highRegister)
        {
            byte[] bytes = new byte[4];
            bytes[0] = (byte)(lowRegister & 0xFF);
            bytes[1] = (byte)(lowRegister >> 8);
            bytes[2] = (byte)(highRegister & 0xFF);
            bytes[3] = (byte)(highRegister >> 8);
            return BitConverter.ToSingle(bytes, 0);
        }

        private static string ToHexString(byte[] data)
        {
            return BitConverter.ToString(data).Replace("-", " ");
        }
    }
}

