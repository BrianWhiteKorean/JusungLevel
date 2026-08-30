using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Ports;
using System.Text;
using System.Windows.Forms;
using JusungBaumer.Dialogs;

namespace JusungBaumer
{
    public partial class FormMain : Form
    {
        private const byte FunctionReadInputRegisters = 0x04;
        private const byte FunctionWriteSingleRegister = 0x06;
        private const ushort DistanceRegisterAddress = 0x00CA;
        private const ushort DistanceRegisterCount = 0x0002;
        private const ushort SlaveIdRegisterAddress = 0x044C;

        private SerialPort serialPort;
        private Timer readTimer;
        private readonly List<byte> rxBuffer = new List<byte>();
        private SerialConnectionSettings connectionSettings = SerialConnectionSettings.CreateDefault();
        private byte? pendingSlaveId;
        private bool restartPollingAfterSlaveIdChange;

        public FormMain()
        {
            InitializeComponent();
            InitializeSlaveIdOptions();
            InitializeReadTimer();
            UpdateConnectionState(false);
            ShowSettings();
        }

        private void InitializeSlaveIdOptions()
        {
            cbNewSlaveId.Items.AddRange(new object[] { "1", "2", "3", "4", "5", "6" });
            cbNewSlaveId.SelectedItem = connectionSettings.SlaveId.ToString();
        }

        private void InitializeReadTimer()
        {
            readTimer = new Timer();
            readTimer.Interval = 500;
            readTimer.Tick += ReadTimer_Tick;
        }

        private void btnSetting_Click(object sender, EventArgs e)
        {
            if (IsConnected)
            {
                MessageBox.Show("Settings cannot be changed while connected.", "Settings",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (DialogSetting dialog = new DialogSetting(connectionSettings))
            {
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    connectionSettings = dialog.ConnectionSettings;
                    ShowSettings();
                    AddLog("Serial settings changed.");
                }
            }
        }

        private void btnConnect_Click(object sender, EventArgs e)
        {
            if (IsConnected)
                return;

            if (string.IsNullOrWhiteSpace(connectionSettings.PortName))
            {
                MessageBox.Show("Select a COM port first.", "Connect",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                serialPort = new SerialPort
                {
                    PortName = connectionSettings.PortName,
                    BaudRate = connectionSettings.BaudRate,
                    DataBits = connectionSettings.DataBits,
                    Parity = connectionSettings.Parity,
                    StopBits = connectionSettings.StopBits,
                    Handshake = Handshake.None,
                    Encoding = Encoding.ASCII,
                    ReadTimeout = 500,
                    WriteTimeout = 500
                };
                serialPort.DataReceived += SerialPort_DataReceived;
                serialPort.Open();

                UpdateConnectionState(true);
                readTimer.Start();
                AddLog("Connected.");
            }
            catch (Exception ex)
            {
                DisposeSerialPort();
                MessageBox.Show(ex.Message, "Connect failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnDisconnect_Click(object sender, EventArgs e)
        {
            Disconnect();
        }

        private void btnSend_Click(object sender, EventArgs e)
        {
            if (!IsConnected)
            {
                MessageBox.Show("Connect the port first.", "Send",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                SendDistanceRequest();
            }
            catch (Exception ex)
            {
                AddLog("Send error: " + ex.Message);
            }
        }

        private void btnSetSlaveId_Click(object sender, EventArgs e)
        {
            if (!IsConnected)
            {
                MessageBox.Show("Connect the port first.", "Set Slave ID",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (cbNewSlaveId.SelectedItem == null)
            {
                MessageBox.Show("Select a new Slave ID first.", "Set Slave ID",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            byte newSlaveId = byte.Parse(cbNewSlaveId.SelectedItem.ToString());

            if (newSlaveId == connectionSettings.SlaveId)
            {
                MessageBox.Show("Current Slave ID and new Slave ID are the same.", "Set Slave ID",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                SetSlaveID(connectionSettings.SlaveId, newSlaveId);
            }
            catch (Exception ex)
            {
                AddLog("Set Slave ID error: " + ex.Message);
            }
        }

        private void ReadTimer_Tick(object sender, EventArgs e)
        {
            if (!IsConnected)
                return;

            try
            {
                SendDistanceRequest();
            }
            catch (Exception ex)
            {
                AddLog("Timer send error: " + ex.Message);
            }
        }

        private void SendDistanceRequest()
        {
            byte[] requestFrame = BuildDistanceRequest(connectionSettings.SlaveId);
            serialPort.Write(requestFrame, 0, requestFrame.Length);
            AddLog("TX HEX  : " + ToHexString(requestFrame));
        }

        private void btnClear_Click(object sender, EventArgs e)
        {
            txtRx.Clear();
        }

        private void SerialPort_DataReceived(object sender, SerialDataReceivedEventArgs e)
        {
            try
            {
                int length = serialPort.BytesToRead;
                byte[] buffer = new byte[length];
                int read = serialPort.Read(buffer, 0, buffer.Length);

                if (read <= 0)
                    return;

                byte[] received = new byte[read];
                Array.Copy(buffer, received, read);

                BeginInvoke((Action)(() => AddReceivedData(received)));
            }
            catch (Exception ex)
            {
                BeginInvoke((Action)(() => AddLog("Receive error: " + ex.Message)));
            }
        }

        //private void AddReceivedData(byte[] data)
        //{
        //    string hex = ToHexString(data);
        //    string ascii = EscapeControlChars(Encoding.ASCII.GetString(data));

        //    AddLog("RX HEX  : " + hex);

        //    if (!string.IsNullOrWhiteSpace(ascii))
        //        AddLog("RX ASCII: " + ascii);
        //}

        private void AddReceivedData(byte[] data)
        {
            AddLog("RX HEX  : " + ToHexString(data));
            rxBuffer.AddRange(data);
            ProcessReceivedFrames();
        }

        private void ProcessReceivedFrames()
        {
            while (rxBuffer.Count >= 8)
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
                    HandleDistanceResponse(frame);
                }
            }
        }

        private int FindResponseStart()
        {
            for (int i = 0; i < rxBuffer.Count - 1; i++)
            {
                if (rxBuffer[i] == connectionSettings.SlaveId
                    && (rxBuffer[i + 1] == FunctionReadInputRegisters
                        || rxBuffer[i + 1] == FunctionWriteSingleRegister))
                {
                    return i;
                }
            }

            return -1;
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
                return 8;

            if (functionCode == FunctionReadInputRegisters)
                return 9;

            return 0;
        }

        private void HandleDistanceResponse(byte[] data)
        {
            if (data.Length < 9
                || data[0] != connectionSettings.SlaveId
                || data[1] != FunctionReadInputRegisters
                || data[2] != 0x04)
            {
                return;
            }

            ushort reg202 = (ushort)((data[3] << 8) | data[4]);
            ushort reg203 = (ushort)((data[5] << 8) | data[6]);

            float distance = ToFloat(reg202, reg203);

            if (float.IsNaN(distance))
            {
                tbDistance.Text = "N/A";
                AddLog("Distance: NaN - Not measurable");
            }
            else
            {
                tbDistance.Text = distance.ToString("F3") + " mm";
                AddLog("Distance: " + distance.ToString("F3") + " mm");
            }
        }

        private static float ToFloat(ushort lowReg, ushort highReg)
        {
            byte[] b = new byte[4];

            b[0] = (byte)(lowReg & 0xFF);
            b[1] = (byte)(lowReg >> 8);
            b[2] = (byte)(highReg & 0xFF);
            b[3] = (byte)(highReg >> 8);

            return BitConverter.ToSingle(b, 0);
        }

        private void AddLog(string message)
        {
            string logLine = DateTime.Now.ToString("HH:mm:ss.fff") + "  " + message;

            txtRx.AppendText(logLine + Environment.NewLine);

            if (message.StartsWith("TX HEX") || message.StartsWith("RX HEX"))
                SaveHexLog(logLine);
        }

        private void SetSlaveID(byte currentSlave, byte newSlave)
        {
            byte[] tx = BuildWriteSingleRegisterRequest(currentSlave, SlaveIdRegisterAddress, newSlave);

            restartPollingAfterSlaveIdChange = readTimer.Enabled;
            readTimer.Stop();
            rxBuffer.Clear();
            pendingSlaveId = newSlave;

            serialPort.Write(tx, 0, tx.Length);

            AddLog("Distance polling stopped for Slave ID change.");
            AddLog(string.Format("Set Slave ID: {0} -> {1}", currentSlave, newSlave));
            AddLog("TX HEX  : " + ToHexString(tx));
        }

        private bool TryHandleSlaveIdChangeResponse(byte[] data)
        {
            if (data.Length < 8
                || data[0] != connectionSettings.SlaveId
                || data[1] != FunctionWriteSingleRegister
                || data[2] != (byte)(SlaveIdRegisterAddress >> 8)
                || data[3] != (byte)(SlaveIdRegisterAddress & 0xFF)
                || data[4] != 0x00
                || pendingSlaveId == null
                || data[5] != pendingSlaveId.Value
                || !HasValidCrc(data, 8))
            {
                return false;
            }

            byte oldSlaveId = connectionSettings.SlaveId;
            connectionSettings.SlaveId = pendingSlaveId.Value;
            pendingSlaveId = null;
            cbNewSlaveId.SelectedItem = connectionSettings.SlaveId.ToString();
            ShowSettings();
            AddLog(string.Format("Slave ID changed: {0} -> {1}", oldSlaveId, connectionSettings.SlaveId));

            if (IsConnected && restartPollingAfterSlaveIdChange)
                readTimer.Start();

            restartPollingAfterSlaveIdChange = false;
            return true;
        }

        private void SaveHexLog(string logLine)
        {
            try
            {
                string logDirectory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Logs");
                string logFile = Path.Combine(logDirectory, DateTime.Now.ToString("yyyyMMdd") + ".log");

                Directory.CreateDirectory(logDirectory);
                File.AppendAllText(logFile, logLine + Environment.NewLine, Encoding.UTF8);
            }
            catch (Exception ex)
            {
                txtRx.AppendText(DateTime.Now.ToString("HH:mm:ss.fff") + "  Log save error: " + ex.Message + Environment.NewLine);
            }
        }

        private void ShowSettings()
        {
            lblSettingValue.Text = string.Format("{0}, {1}, {2}, {3}, {4}",
                string.IsNullOrWhiteSpace(connectionSettings.PortName) ? "COM not selected" : connectionSettings.PortName,
                connectionSettings.BaudRate,
                connectionSettings.DataBits,
                connectionSettings.Parity,
                connectionSettings.StopBits) + string.Format(", Slave ID {0}", connectionSettings.SlaveId);
        }

        private void FormMain_FormClosing(object sender, FormClosingEventArgs e)
        {
            Disconnect();
        }

        private void Disconnect()
        {
            if (!IsConnected)
                return;

            readTimer.Stop();
            DisposeSerialPort();
            UpdateConnectionState(false);
            AddLog("Disconnected.");
        }

        private void DisposeSerialPort()
        {
            if (serialPort != null)
            {
                serialPort.DataReceived -= SerialPort_DataReceived;
                if (serialPort.IsOpen)
                    serialPort.Close();
                serialPort.Dispose();
                serialPort = null;
            }

            rxBuffer.Clear();
        }

        private void UpdateConnectionState(bool connected)
        {
            lblStatus.Text = connected ? "Status: Connected" : "Status: Ready";
            btnConnect.Enabled = !connected;
            btnDisconnect.Enabled = connected;
            btnSetting.Enabled = !connected;
            btnSend.Enabled = connected;
            btnSetSlaveId.Enabled = connected;
        }

        private bool IsConnected
        {
            get { return serialPort != null && serialPort.IsOpen; }
        }

        private static string EscapeControlChars(string text)
        {
            return text
                .Replace("\r", "\\r")
                .Replace("\n", "\\n")
                .Replace("\t", "\\t");
        }

        private static string ToHexString(byte[] data)
        {
            return BitConverter.ToString(data).Replace("-", " ");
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
                return false;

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
    }
}
