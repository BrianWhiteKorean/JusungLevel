using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO.Ports;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using LevelSimulator.UserControls;

namespace LevelSimulator
{
    public partial class FormMain : Form
    {
        private readonly SerialPort _serialPort = new SerialPort();
        private readonly List<UcAdjustment> _adjustments = new List<UcAdjustment>();
        private readonly Timer _txTimer = new Timer();
        private string _portName = "COM1";
        private int _baudRate = 9600;

        public FormMain()
        {
            InitializeComponent();
            InitializeAdjustments();
            InitializeTxTimer();
            UpdateTxPreview();
            UpdateConnectionStatus();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            CloseSerialPort();
            base.OnFormClosing(e);
        }

        private void InitializeAdjustments()
        {
            AddAdjustment("P1 (Left-Front)", "P1", Color.FromArgb(0, 90, 210), 4.92m);
            AddAdjustment("P2 (Right-Front)", "P2", Color.FromArgb(73, 150, 56), 5.08m);
            AddAdjustment("P3 (Left-Rear)", "P3", Color.FromArgb(230, 112, 39), 4.95m);
            AddAdjustment("P4 (Right-Rear)", "P4", Color.FromArgb(120, 83, 220), 5.13m);
        }

        private void AddAdjustment(string displayName, string channel, Color accentColor, decimal value)
        {
            var adjustment = new UcAdjustment(displayName, channel, accentColor)
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(0),
                Value = value
            };

            adjustment.ApplyRequested += Adjustment_ApplyRequested;
            adjustment.ValueChanged += Adjustment_ValueChanged;
            _adjustments.Add(adjustment);
            tableAdjustments.Controls.Add(adjustment);
        }

        private void InitializeTxTimer()
        {
            _txTimer.Interval = Decimal.ToInt32(numTxInterval.Value);
            _txTimer.Tick += TxTimer_Tick;
        }

        private void Adjustment_ApplyRequested(object sender, EventArgs e)
        {
            UpdateTxPreview();
            SendSerialFrame(BuildTxFrame(), true);
        }

        private void Adjustment_ValueChanged(object sender, EventArgs e)
        {
            UpdateTxPreview();
        }

        private void TxTimer_Tick(object sender, EventArgs e)
        {
            SendSerialFrame(BuildTxFrame(), false);
        }

        private void BtnSerialSettings_Click(object sender, EventArgs e)
        {
            bool wasConnected = _serialPort.IsOpen;

            using (var dialog = new FormSerialSettings(_portName, _baudRate, wasConnected))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                if (wasConnected)
                {
                    CloseSerialPort();
                    UpdateConnectionStatus();
                    lblStatus.Text = "통신 중지";
                    return;
                }

                _portName = dialog.PortName;
                _baudRate = dialog.BaudRate;
            }

            ReopenSerialPort();
            UpdateConnectionStatus();
        }

        private void NumTxInterval_ValueChanged(object sender, EventArgs e)
        {
            _txTimer.Interval = Decimal.ToInt32(numTxInterval.Value);
        }

        private void UpdateTxPreview()
        {
            txtTxPreview.Text = ToPreviewText(BuildTxFrame());
        }

        private string BuildTxFrame()
        {
            string payload = string.Join(
                ",",
                _adjustments.Select(adjustment => string.Format(
                    CultureInfo.InvariantCulture,
                    "{0}={1:0.00}",
                    adjustment.Channel,
                    adjustment.Value)));

            return string.Format(
                CultureInfo.InvariantCulture,
                "${0}*{1}\r\n",
                payload,
                CalculateChecksum(payload));
        }

        private static string CalculateChecksum(string payload)
        {
            byte checksum = 0;
            foreach (byte value in Encoding.ASCII.GetBytes(payload))
            {
                checksum ^= value;
            }

            return checksum.ToString("X2", CultureInfo.InvariantCulture);
        }

        private static string ToPreviewText(string frame)
        {
            return frame.Replace("\r", "<CR>").Replace("\n", "<LF>");
        }

        private void SendSerialFrame(string frame, bool showError)
        {
            try
            {
                EnsureSerialPortOpen();
                _serialPort.Write(frame);
                lblStatus.Text = string.Format("송신 완료: {0}", ToPreviewText(frame));
            }
            catch (Exception ex)
            {
                _txTimer.Enabled = false;
                lblStatus.Text = "송신 실패";

                if (showError)
                {
                    MessageBox.Show(
                        this,
                        ex.Message,
                        "시리얼 송신 오류",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                }
            }
        }

        private void EnsureSerialPortOpen()
        {
            if (string.IsNullOrWhiteSpace(_portName))
            {
                throw new InvalidOperationException("통신포트를 설정하세요.");
            }

            if (_serialPort.IsOpen)
            {
                return;
            }

            _serialPort.PortName = _portName;
            _serialPort.BaudRate = _baudRate;
            _serialPort.Open();
            _txTimer.Enabled = true;
            UpdateConnectionStatus();
        }

        private void ReopenSerialPort()
        {
            CloseSerialPort();

            try
            {
                EnsureSerialPortOpen();
            }
            catch (Exception ex)
            {
                _txTimer.Enabled = false;
                lblStatus.Text = "포트 열기 실패";
                MessageBox.Show(
                    this,
                    ex.Message,
                    "통신 설정 오류",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }
        }

        private void CloseSerialPort()
        {
            _txTimer.Enabled = false;

            if (_serialPort.IsOpen)
            {
                _serialPort.Close();
            }
        }

        private void UpdateConnectionStatus()
        {
            lblConnection.Text = string.Format(
                "{0} / {1} bps / {2}",
                string.IsNullOrWhiteSpace(_portName) ? "포트 미설정" : _portName,
                _baudRate,
                _serialPort.IsOpen ? "Open" : "Closed");
        }
    }
}
