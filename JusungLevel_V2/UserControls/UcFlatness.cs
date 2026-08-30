using System;
using System.Drawing;
using System.IO.Ports;
using System.Windows.Forms;
using JusungLevel_V2.Classes;
using JusungLevel_V2.Classes.Flatness;
using JusungLevel_V2.Classes.Recording;
using FlatnessMeasurement = JusungLevel_V2.Classes.Flatness.Measurement;

namespace JusungLevel_V2
{
    public partial class UcFlatness : UserControl
    {
        private readonly DisplayRect _displayRect = new DisplayRect();
        private readonly Timer _clockTimer;
        private readonly Timer _pressedButtonTimer;
        private readonly SerialPort _serialPort = new SerialPort();
        private const float SystemTimeFontSize = 12F;
        private readonly ZeroCalibrationModule zeroCalibration;
        private readonly SensorQuantityPanel sensorQuantityPanel;
        private readonly FlatnessMeasurement measurement;
        private readonly MeasurementResult measurementResult;
        private readonly SensorInputValues sensorInputValues;
        private readonly HorizontalFlatnessGraph horizontalFlatnessGraph;
        private readonly Rectangle _levelingMenuBounds = new Rectangle(10, 50, 100, 100);
        private readonly Rectangle _flatnessMenuBounds = new Rectangle(10, 160, 100, 100);
        private readonly Rectangle _historyMenuBounds = new Rectangle(10, 270, 100, 100);
        private readonly Rectangle _dataMenuBounds = new Rectangle(10, 380, 100, 100);
        private readonly Rectangle _alarmMenuBounds = new Rectangle(10, 490, 100, 100);
        private readonly Rectangle _systemMenuBounds = new Rectangle(10, 600, 100, 100);
        private readonly Rectangle _koreanLanguageBounds = RectHelper.FromLTRB(1304, 10, 1386, 40);
        private readonly Rectangle _englishLanguageBounds = RectHelper.FromLTRB(1395, 10, 1478, 40);
        private readonly Rectangle _serialSettingsBounds = RectHelper.FromLTRB(1486, 10, 1596, 40);
        private readonly Rectangle _serialStatusBounds = RectHelper.FromLTRB(1606, 10, 1910, 40);
        private string _portName = "COM1";
        private int _baudRate = 9600;
        private bool _isSimulationMode;
        private bool _isClosing;
        private bool _isKorean = true;
        private PressedButtonKind _pressedButton = PressedButtonKind.None;

        public event EventHandler LevelingRequested;
        public event EventHandler FlatnessRequested;

        public bool IsCommunicationConnected
        {
            get { return _serialPort.IsOpen || _isSimulationMode; }
        }

        public UcFlatness()
        {
            InitializeComponent();
            zeroCalibration = new ZeroCalibrationModule(120, 50, 386, 165);
            zeroCalibration.SetButtonBounds(RectHelper.FromLTRB(130, 94, 376, 135));
            SharedZeroCalibration.ApplyTo(zeroCalibration);
            sensorQuantityPanel = new SensorQuantityPanel(120, 176);
            measurement = new FlatnessMeasurement(395, 50, 635, 235);
            measurementResult = new MeasurementResult(645, 50, 1909, 235);
            horizontalFlatnessGraph = new HorizontalFlatnessGraph(395, 246, 1530, 553);
            sensorInputValues = new SensorInputValues(120, 565, 780, 820);

            SetMainImage(Properties.Resources._02_flatness_kr_1);
            pictureBox1.Paint += pictureBox1_Paint;
            pictureBox1.MouseDown += pictureBox1_MouseDown;
            pictureBox1.MouseClick += pictureBox1_MouseClick;
            pictureBox1.MouseLeave += pictureBox1_MouseLeave;
            pictureBox1.MouseMove += pictureBox1_MouseMove;
            Disposed += UcFlatness_Disposed;

            _clockTimer = new Timer();
            _clockTimer.Interval = 1000;
            _clockTimer.Tick += clockTimer_Tick;
            _clockTimer.Start();

            _pressedButtonTimer = new Timer();
            _pressedButtonTimer.Interval = 120;
            _pressedButtonTimer.Tick += pressedButtonTimer_Tick;
        }

        private void UcFlatness_Disposed(object sender, EventArgs e)
        {
            ReleaseRuntimeResources();
        }

        private void ReleaseRuntimeResources()
        {
            if (_isClosing)
            {
                return;
            }

            _isClosing = true;
            _clockTimer.Stop();
            _clockTimer.Dispose();
            _pressedButtonTimer.Stop();
            _pressedButtonTimer.Dispose();
            CloseSerialPort();
            _serialPort.Dispose();
        }

        private void clockTimer_Tick(object sender, EventArgs e)
        {
            pictureBox1.Invalidate(_displayRect.SystemTime);
            pictureBox1.Invalidate(_serialStatusBounds);
        }

        private void pictureBox1_Paint(object sender, PaintEventArgs e)
        {
            DrawText(e.Graphics, _displayRect.SystemTime, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"), Color.White, SystemTimeFontSize);
            DrawSerialStatus(e.Graphics);
            sensorQuantityPanel.Draw(e.Graphics);
            measurementResult.Draw(e.Graphics);
            horizontalFlatnessGraph.Draw(e.Graphics);
            sensorInputValues.Draw(e.Graphics);
            measurement.Draw(e.Graphics, Font);
            DrawPressedButtonOverlay(e.Graphics);
        }

        private void pictureBox1_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left)
            {
                return;
            }

            PressedButtonKind pressedButton = GetPressedButton(e.Location);
            if (pressedButton == PressedButtonKind.None)
            {
                return;
            }

            _pressedButton = pressedButton;
            pictureBox1.Invalidate(GetPressedButtonDrawBounds(pressedButton));
            pictureBox1.Update();
            _pressedButtonTimer.Stop();
            _pressedButtonTimer.Start();
        }

        private void pictureBox1_MouseClick(object sender, MouseEventArgs e)
        {
            if (_levelingMenuBounds.Contains(e.Location))
            {
                OnLevelingRequested();
                return;
            }

            if (_flatnessMenuBounds.Contains(e.Location))
            {
                OnFlatnessRequested();
                return;
            }

            if (zeroCalibration.HandleClick(e.Location))
            {
                ShowZeroCalibrationSettings();
                return;
            }

            if (measurement.HandleClick(e.Location))
            {
                pictureBox1.Invalidate(measurement.SpeedComboDropDownBounds);
                pictureBox1.Invalidate(measurement.Bounds);
                return;
            }

            if (horizontalFlatnessGraph.HandleClick(e.Location))
            {
                pictureBox1.Invalidate(horizontalFlatnessGraph.Bounds);
                return;
            }

            if (_koreanLanguageBounds.Contains(e.Location))
            {
                _isKorean = true;
                sensorQuantityPanel.SetKorean(_isKorean);
                SetMainImage(Properties.Resources._02_flatness_kr_1);
                return;
            }

            if (_englishLanguageBounds.Contains(e.Location))
            {
                _isKorean = false;
                sensorQuantityPanel.SetKorean(_isKorean);
                SetMainImage(Properties.Resources._02_flatness_en_1);
                return;
            }

            if (sensorQuantityPanel.HandleClick(e.Location))
            {
                horizontalFlatnessGraph.SetVisibleSensorCount(sensorQuantityPanel.SensorCount);
                sensorInputValues.SetVisibleSensorCount(sensorQuantityPanel.SensorCount);
                pictureBox1.Invalidate(horizontalFlatnessGraph.Bounds);
                pictureBox1.Invalidate(sensorInputValues.Bounds);
                pictureBox1.Invalidate(sensorQuantityPanel.Bounds);
                return;
            }

            if (_serialSettingsBounds.Contains(e.Location))
            {
                ShowSerialSettings();
                pictureBox1.Invalidate(_serialStatusBounds);
            }
        }

        private void pictureBox1_MouseMove(object sender, MouseEventArgs e)
        {
            bool isClickable = _levelingMenuBounds.Contains(e.Location)
                || _flatnessMenuBounds.Contains(e.Location)
                || _historyMenuBounds.Contains(e.Location)
                || _dataMenuBounds.Contains(e.Location)
                || _alarmMenuBounds.Contains(e.Location)
                || _systemMenuBounds.Contains(e.Location)
                || zeroCalibration.ButtonBounds.Contains(e.Location)
                || measurement.IsClickable(e.Location)
                || horizontalFlatnessGraph.IsClickable(e.Location)
                || sensorQuantityPanel.IsClickable(e.Location)
                || _koreanLanguageBounds.Contains(e.Location)
                || _englishLanguageBounds.Contains(e.Location)
                || _serialSettingsBounds.Contains(e.Location);

            pictureBox1.Cursor = isClickable ? Cursors.Hand : Cursors.Default;
        }

        private void pictureBox1_MouseLeave(object sender, EventArgs e)
        {
            ClearPressedButton();
        }

        private void pressedButtonTimer_Tick(object sender, EventArgs e)
        {
            _pressedButtonTimer.Stop();
            ClearPressedButton();
        }

        private void SetMainImage(Image image)
        {
            if (pictureBox1.Image == image)
            {
                return;
            }

            pictureBox1.Image = image;
            pictureBox1.Size = image.Size;
            Size = image.Size;
        }

        private void ShowZeroCalibrationSettings()
        {
            try
            {
                SharedZeroCalibration.ApplyTo(zeroCalibration);

                using (var dialog = new FormZeroCalibrationSettings(
                    SerialSensorFrame.Create(0.0, 0.0, 0.0, 0.0),
                    false,
                    zeroCalibration,
                    null))
                {
                    if (dialog.ShowDialog(this) != DialogResult.OK)
                    {
                        return;
                    }

                    zeroCalibration.SetOffsets(
                        dialog.P1Offset,
                        dialog.P2Offset,
                        dialog.P3Offset,
                        dialog.P4Offset);
                    SharedZeroCalibration.UpdateFrom(zeroCalibration);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Zero Calibration 오류", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ShowSerialSettings()
        {
            bool wasConnected = IsCommunicationConnected;

            using (var dialog = new FormSerialSettings(GlobalSettings.SensorType, _portName, _baudRate, wasConnected))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                if (wasConnected)
                {
                    CloseSerialPort();
                    pictureBox1.Invalidate(_serialStatusBounds);
                    return;
                }

                GlobalSettings.SensorType = dialog.SensorType;
                _portName = dialog.PortName;
                _baudRate = dialog.BaudRate;

                if (!TryOpenSerialPort())
                {
                    _isSimulationMode = false;
                }

                pictureBox1.Invalidate(_serialStatusBounds);
            }
        }

        private bool TryOpenSerialPort()
        {
            try
            {
                EnsureSerialPortOpen();
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "통신 설정 오류", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }

            return false;
        }

        private void EnsureSerialPortOpen()
        {
            if (GlobalSettings.SensorType == SensorType.Simulator)
            {
                _isSimulationMode = true;
                return;
            }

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
            _serialPort.DataBits = 8;
            _serialPort.Parity = GlobalSettings.SensorType == SensorType.Baumer ? Parity.Even : Parity.None;
            _serialPort.StopBits = StopBits.One;
            _serialPort.Handshake = Handshake.None;
            _serialPort.ReadTimeout = 500;
            _serialPort.WriteTimeout = 500;
            _serialPort.Open();
        }

        private void CloseSerialPort()
        {
            try
            {
                if (_serialPort.IsOpen)
                {
                    _serialPort.DiscardInBuffer();
                    _serialPort.Close();
                }

                _isSimulationMode = false;
            }
            catch (ObjectDisposedException)
            {
            }
            catch (InvalidOperationException)
            {
            }
        }

        private string GetSerialStatusText()
        {
            if (_isSimulationMode)
            {
                return "Simulation / 200 ms / Open";
            }

            if (GlobalSettings.SensorType == SensorType.Baumer)
            {
                return string.Format(
                    "Baumer / {0} / {1} bps / {2}",
                    string.IsNullOrWhiteSpace(_portName) ? "Port not set" : _portName,
                    _baudRate,
                    _serialPort.IsOpen ? "Open" : "Closed");
            }

            return string.Format(
                "Simulator / {0} / {1} bps / {2}",
                string.IsNullOrWhiteSpace(_portName) ? "Port not set" : _portName,
                _baudRate,
                _serialPort.IsOpen ? "Open" : "Closed");
        }

        private void DrawSerialStatus(Graphics graphics)
        {
            using (Brush backgroundBrush = new SolidBrush(Color.Black))
            using (Brush textBrush = new SolidBrush(Color.FromArgb(0, 180, 255)))
            using (StringFormat format = new StringFormat())
            {
                string statusText = GetSerialStatusText();
                Rectangle backgroundRect = Rectangle.Inflate(_serialStatusBounds, -3, -3);
                Rectangle textRect = Rectangle.Inflate(_serialStatusBounds, -8, -2);

                format.Alignment = StringAlignment.Center;
                format.LineAlignment = StringAlignment.Center;
                format.Trimming = StringTrimming.EllipsisCharacter;
                format.FormatFlags = StringFormatFlags.NoWrap;

                graphics.FillRectangle(backgroundBrush, backgroundRect);

                using (Font font = CreateSerialStatusFont(graphics, statusText, textRect.Width, format))
                using (Region previousClip = graphics.Clip.Clone())
                {
                    graphics.SetClip(textRect);
                    graphics.DrawString(statusText, font, textBrush, textRect, format);
                    graphics.Clip = previousClip;
                }
            }
        }

        private Font CreateSerialStatusFont(Graphics graphics, string text, int maxWidth, StringFormat format)
        {
            for (float fontSize = 10F; fontSize >= 7F; fontSize -= 0.5F)
            {
                using (Font testFont = new Font(Font.FontFamily, fontSize, FontStyle.Bold))
                {
                    if (graphics.MeasureString(text, testFont, maxWidth, format).Width <= maxWidth)
                    {
                        return new Font(Font.FontFamily, fontSize, FontStyle.Bold);
                    }
                }
            }

            return new Font(Font.FontFamily, 8F, FontStyle.Bold);
        }

        private void DrawText(Graphics graphics, Rectangle rect, string text, Color color, float fontSize)
        {
            using (Brush brush = new SolidBrush(color))
            using (Font font = new Font(Font.FontFamily, fontSize, Font.Style))
            using (StringFormat format = new StringFormat())
            {
                format.Alignment = StringAlignment.Near;
                format.LineAlignment = StringAlignment.Center;
                format.Trimming = StringTrimming.EllipsisCharacter;

                graphics.DrawString(text, font, brush, rect, format);
            }
        }

        private PressedButtonKind GetPressedButton(Point location)
        {
            if (zeroCalibration.ButtonBounds.Contains(location))
            {
                return PressedButtonKind.ZeroCal;
            }

            if (measurement.StartButtonBounds.Contains(location))
            {
                return PressedButtonKind.Start;
            }

            if (measurement.StopButtonBounds.Contains(location))
            {
                return PressedButtonKind.Stop;
            }

            return PressedButtonKind.None;
        }

        private void DrawPressedButtonOverlay(Graphics graphics)
        {
            if (_pressedButton == PressedButtonKind.None)
            {
                return;
            }

            Image image = GetPressedButtonImage(_pressedButton);
            if (image == null)
            {
                return;
            }

            graphics.DrawImage(image, GetPressedButtonDrawBounds(_pressedButton));
        }

        private Image GetPressedButtonImage(PressedButtonKind button)
        {
            switch (button)
            {
                case PressedButtonKind.ZeroCal:
                    return Properties.Resources.ZeroCal_flatness_on;
                case PressedButtonKind.Start:
                    if (_isKorean)
                    {
                        return Properties.Resources.start_flatness_on_kr;
                    }

                    return Properties.Resources.start_flatness_on_en;
                case PressedButtonKind.Stop:
                    if (_isKorean)
                    {
                        return Properties.Resources.stop_flatness_on_kr;
                    }

                    return Properties.Resources.stop_flatness_on_en;
                default:
                    return null;
            }
        }

        private Rectangle GetPressedButtonDrawBounds(PressedButtonKind button)
        {
            switch (button)
            {
                case PressedButtonKind.ZeroCal:
                    return zeroCalibration.ButtonBounds;
                case PressedButtonKind.Start:
                    return measurement.StartButtonBounds;
                case PressedButtonKind.Stop:
                    return measurement.StopButtonBounds;
                default:
                    return Rectangle.Empty;
            }
        }

        private void ClearPressedButton()
        {
            if (_pressedButton == PressedButtonKind.None)
            {
                return;
            }

            Rectangle bounds = GetPressedButtonDrawBounds(_pressedButton);
            _pressedButton = PressedButtonKind.None;
            pictureBox1.Invalidate(bounds);
        }

        private void OnLevelingRequested()
        {
            EventHandler handler = LevelingRequested;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }

        private void OnFlatnessRequested()
        {
            EventHandler handler = FlatnessRequested;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }

        private enum PressedButtonKind
        {
            None,
            ZeroCal,
            Start,
            Stop
        }
    }
}
