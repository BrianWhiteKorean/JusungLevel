using System;
using System.IO;
using System.IO.Ports;
using System.Text;
using System.Windows.Forms;
using JusungBaumer.Dialogs;

namespace JusungBaumer
{
    public partial class FormMain : Form
    {
        private static readonly byte[] DistanceRequestFrame = new byte[]
        {
            0x01, 0x04, 0x00, 0xCA, 0x00, 0x02, 0x51, 0xF5
        };

        private SerialPort serialPort;
        private Timer readTimer;
        private SerialConnectionSettings connectionSettings = SerialConnectionSettings.CreateDefault();

        public FormMain()
        {
            InitializeComponent();
            InitializeReadTimer();
            UpdateConnectionState(false);
            ShowSettings();
        }

        private void InitializeReadTimer()
        {
            readTimer = new Timer();
            readTimer.Interval = 100;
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
            serialPort.Write(DistanceRequestFrame, 0, DistanceRequestFrame.Length);
            AddLog("TX HEX  : " + ToHexString(DistanceRequestFrame));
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

            if (data.Length >= 9 &&
                data[0] == 0x01 &&
                data[1] == 0x04 &&
                data[2] == 0x04)
            {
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
                connectionSettings.StopBits);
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
        }

        private void UpdateConnectionState(bool connected)
        {
            lblStatus.Text = connected ? "Status: Connected" : "Status: Ready";
            btnConnect.Enabled = !connected;
            btnDisconnect.Enabled = connected;
            btnSetting.Enabled = !connected;
            btnSend.Enabled = connected;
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
    }
}
