using JusungLevel_V2.Classes;
using JusungLevel_V2.Classes.Recording;
using System;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.IO.Ports;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace JusungLevel_V2.UserControls
{
    public partial class UcRecording : UserControl
    {
        private readonly DisplayRect _displayRect = new DisplayRect();
        private readonly Timer _clockTimer;
        private readonly Timer _measurementSampleTimer;
        private readonly Timer _simulationTimer;
        private readonly Timer _pressedButtonTimer;
        private readonly SerialPort _serialPort = new SerialPort();
        private readonly StringBuilder _rxBuffer = new StringBuilder();
        private readonly BaumerModbusRtuPoller _baumerPoller = new BaumerModbusRtuPoller();
        private readonly MeasurementFrameLogger _measurementFrameLogger = new MeasurementFrameLogger();
        private readonly Random _simulationRandom = new Random();
        private static readonly Size MainImageSize = new Size(1920, 1000);
        private const float SystemTimeFontSize = 12F;
        private const double SimulationOkSeconds = 10.0;
        private const double SimulationRejectSeconds = 5.0;
        private const int ScreenCaptureSettleDelayMilliseconds = 200;

        private string _portName = "COM1";
        private int _baudRate = 9600;
        private bool _isSimulationMode;
        private Rectangle _simulationToggleBounds;
        private Rectangle _koreanLanguageBounds;
        private Rectangle _englishLanguageBounds;
        private Rectangle _serialSettingsBounds;
        private Rectangle _serialStatusBounds;
        private Rectangle _saveResultBounds;
        private Rectangle _projectNoMetadataBounds;
        private Rectangle _adjustedByMetadataBounds;
        private Rectangle _targetGuidanceBounds;
        private Rectangle _tiltGuidanceBounds;
        private Rectangle _levelingMenuBounds;
        private Rectangle _flatnessMenuBounds;
        private Rectangle _historyMenuBounds;
        private Rectangle _dataMenuBounds;
        private Rectangle _alarmMenuBounds;
        private Rectangle _systemMenuBounds;
        private TextBox _targetHeightTextBox;
        private TextBox _projectNoTextBox;
        private TextBox _adjustedByTextBox;
        private bool _isEditingTargetHeight;
        private bool _isClosing;
        private DisplayLanguage _currentLanguage = DisplayLanguage.Korean;
        private PressedButtonKind _pressedButton = PressedButtonKind.None;
        private DateTime _lastMeasurementSampleAt = DateTime.MinValue;
        private DateTime _lastSensorFrameReceivedAt = DateTime.MinValue;
        private SerialSensorFrame _lastLiveSensorFrame;
        private DateTime _simulationStartedAt = DateTime.MinValue;

        private ZeroCalibrationModule zeroCalibration;
        private TargetReference targetReference;
        private LevelingResult levelingResult;
        private SensorReadings sensorReadings;
        private TiltView tiltView;
        private HeightMap heightMap;
        private AdjustInstructions adjustInstructions;
        private HistoryLog historyLog;
        private SystemStatus systemStatus;
        private Measurement measurement;

        public event EventHandler LevelingRequested;
        public event EventHandler FlatnessRequested;

        public bool IsCommunicationConnected
        {
            get { return _serialPort.IsOpen || _isSimulationMode; }
        }

        public UcRecording()
        {
            InitializeComponent();
            Text = ApplicationVersion.MainFormTitle;
            SetMainImage(Properties.Resources._01_recording_kr);

            pictureBox1.Paint += pictureBox1_Paint;
            pictureBox1.MouseDown += pictureBox1_MouseDown;
            pictureBox1.MouseUp += pictureBox1_MouseUp;
            pictureBox1.MouseLeave += pictureBox1_MouseLeave;
            pictureBox1.MouseClick += pictureBox1_MouseClick;
            pictureBox1.MouseMove += pictureBox1_MouseMove;
            _serialPort.DataReceived += serialPort_DataReceived;

            _clockTimer = new Timer();
            _clockTimer.Interval = 1000;
            _clockTimer.Tick += clockTimer_Tick;
            _clockTimer.Start();

            _measurementSampleTimer = new Timer();
            _measurementSampleTimer.Interval = 100;
            _measurementSampleTimer.Tick += measurementSampleTimer_Tick;

            _simulationTimer = new Timer();
            _simulationTimer.Interval = 200;
            _simulationTimer.Tick += simulationTimer_Tick;

            _pressedButtonTimer = new Timer();
            _pressedButtonTimer.Interval = 120;
            _pressedButtonTimer.Tick += pressedButtonTimer_Tick;

            InitRect();
            ConfigureTargetHeightEditor();
            ConfigureResultMetadataEditors();
            ApplyTargetReferenceToResult();
            ConfigureBaumerPolling();
        }

        private void UcLeveling_Load(object sender, EventArgs e)
        {
            //Size = new Size(1536+10, 1024+40);
        }

        public void InitRect()
        {
            int Y(int value)
            {
                return RectHelper.ShiftForNewBackground(value);
            }

            zeroCalibration = new ZeroCalibrationModule(120, Y(58), 376, Y(245));
            SharedZeroCalibration.ApplyTo(zeroCalibration);
            measurement = new Measurement(386, Y(58), 642, Y(237));
            targetReference = new TargetReference(652, Y(58), 908, Y(237));
            levelingResult = new LevelingResult(918, Y(58), 1908, Y(245));
            sensorReadings = new SensorReadings(120, Y(253), 643, Y(501));
            tiltView = new TiltView(653, Y(253), 1398, Y(501));
            heightMap = new HeightMap(1409, Y(253), 1919, Y(501));
            adjustInstructions = new AdjustInstructions(120, Y(507), 1239, Y(829));
            historyLog = new HistoryLog(120, Y(837), 1239, Y(990));
            systemStatus = new SystemStatus(1250, Y(724), 1590, Y(846), SystemStatusOwner.Recording);
            _simulationToggleBounds = RectHelper.FromLTRB(12, 6, 64, 40);
            _koreanLanguageBounds = RectHelper.FromLTRB(1304, 10, 1386, 40);
            _englishLanguageBounds = RectHelper.FromLTRB(1395, 10, 1478, 40);
            _serialSettingsBounds = RectHelper.FromLTRB(1486, 10, 1596, 40);
            _serialStatusBounds = RectHelper.FromLTRB(1606, 10, 1910, 40);
            _saveResultBounds = RectHelper.FromLTRB(1610, 595, 1900, 635);
            _projectNoMetadataBounds = RectHelper.FromLTRB(1610, 650, 1900, 680);
            _adjustedByMetadataBounds = RectHelper.FromLTRB(1610, 680, 1900, 710);
            _targetGuidanceBounds = RectHelper.FromLTRB(874, 58, 897, 80);
            _tiltGuidanceBounds = RectHelper.FromLTRB(774, 241, 819, 286);
            _levelingMenuBounds = RectHelper.FromLTRB(10, 50, 110, 150);
            _flatnessMenuBounds = RectHelper.FromLTRB(10, 160, 110, 260);
            _historyMenuBounds = RectHelper.FromLTRB(10, 270, 110, 370);
            _dataMenuBounds = RectHelper.FromLTRB(10, 380, 110, 480);
            _alarmMenuBounds = RectHelper.FromLTRB(10, 490, 110, 590);
            _systemMenuBounds = RectHelper.FromLTRB(10, 600, 110, 700);
        }

        private void ConfigureTargetHeightEditor()
        {
            Rectangle targetRect = targetReference.ValueRects["TargetHeight"];

            _targetHeightTextBox = new TextBox
            {
                BorderStyle = BorderStyle.None,
                BackColor = Color.FromArgb(3, 10, 13),
                ForeColor = Color.FromArgb(205, 88, 255),
                Font = new Font(Font.FontFamily, 26F, FontStyle.Bold),
                Location = new Point(targetRect.Left, targetRect.Top + 8),
                Size = new Size(targetRect.Width - 30, targetRect.Height),
                Multiline = false,
                TextAlign = HorizontalAlignment.Left,
                Visible = false
            };

            _targetHeightTextBox.KeyDown += targetHeightTextBox_KeyDown;
            _targetHeightTextBox.Leave += targetHeightTextBox_Leave;
            pictureBox1.Controls.Add(_targetHeightTextBox);
        }

        private void ConfigureResultMetadataEditors()
        {
            _projectNoTextBox = CreateResultMetadataTextBox(new Point(1695, 655), new Size(205, 20));
            _adjustedByTextBox = CreateResultMetadataTextBox(new Point(1695, 686), new Size(205, 20));

            _projectNoTextBox.Leave += resultMetadataTextBox_Leave;
            _adjustedByTextBox.Leave += resultMetadataTextBox_Leave;
            _projectNoTextBox.KeyDown += resultMetadataTextBox_KeyDown;
            _adjustedByTextBox.KeyDown += resultMetadataTextBox_KeyDown;

            pictureBox1.Controls.Add(_projectNoTextBox);
            pictureBox1.Controls.Add(_adjustedByTextBox);
        }

        private TextBox CreateResultMetadataTextBox(Point location, Size size)
        {
            return new TextBox
            {
                BorderStyle = BorderStyle.None,
                BackColor = Color.FromArgb(1, 14, 21),
                ForeColor = Color.White,
                Font = new Font(Font.FontFamily, 9F, FontStyle.Bold),
                Location = location,
                Size = size,
                TabStop = true,
                Visible = false
            };
        }

        private void clockTimer_Tick(object sender, EventArgs e)
        {
            pictureBox1.Invalidate(_displayRect.SystemTime);
            pictureBox1.Invalidate(_serialStatusBounds);
            pictureBox1.Invalidate(adjustInstructions.Bounds);
            UpdateSystemStatus();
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
            _measurementSampleTimer.Stop();
            _measurementSampleTimer.Dispose();
            _simulationTimer.Stop();
            _simulationTimer.Dispose();
            _pressedButtonTimer.Stop();
            _pressedButtonTimer.Dispose();
            _measurementFrameLogger.Dispose();
            _serialPort.DataReceived -= serialPort_DataReceived;
            CloseSerialPort();
            _serialPort.Dispose();
        }

        private void StartMeasurementFrameLog(string sourceName)
        {
            try
            {
                _measurementFrameLogger.Start(sourceName);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "측정 데이터 로그 파일을 생성할 수 없습니다." + Environment.NewLine + ex.Message, "Measurement Log", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void pictureBox1_Paint(object sender, PaintEventArgs e)
        {
            zeroCalibration.Draw(e.Graphics, Font);
            targetReference.Draw(e.Graphics, Font);
            levelingResult.Draw(e.Graphics, Font);
            sensorReadings.Draw(e.Graphics, Font);
            tiltView.Draw(e.Graphics, Font);
            heightMap.Draw(e.Graphics, Font);
            adjustInstructions.Draw(e.Graphics, Font);
            historyLog.Draw(e.Graphics, Font);
            systemStatus.Draw(e.Graphics, Font);
            DrawResultMetadata(e.Graphics);
            DrawText(e.Graphics, _displayRect.SystemTime, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"), Color.White, SystemTimeFontSize);
            DrawSerialStatus(e.Graphics);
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

        private void pictureBox1_MouseUp(object sender, MouseEventArgs e)
        {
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

            //if (_simulationToggleBounds.Contains(e.Location))
            //{
            //    ToggleSimulationMode();
            //    return;
            //}

            if (_koreanLanguageBounds.Contains(e.Location))
            {
                _currentLanguage = DisplayLanguage.Korean;
                SetMainImage(Properties.Resources._01_recording_kr);
                return;
            }

            if (_englishLanguageBounds.Contains(e.Location))
            {
                _currentLanguage = DisplayLanguage.English;
                SetMainImage(Properties.Resources._01_recording_en);
                return;
            }

            if (_serialSettingsBounds.Contains(e.Location))
            {
                EndResultMetadataEditing();
                ShowSerialSettings();
                pictureBox1.Invalidate(_serialStatusBounds);
                return;
            }

            if (_saveResultBounds.Contains(e.Location))
            {
                EndResultMetadataEditing();
                SaveCurrentScreenAsPdf();
                return;
            }

            if (_targetGuidanceBounds.Contains(e.Location))
            {
                EndResultMetadataEditing();
                ShowGuidancePopup(Properties.Resources.tooltip_목표값, _targetGuidanceBounds);
                return;
            }

            if (_tiltGuidanceBounds.Contains(e.Location))
            {
                EndResultMetadataEditing();
                ShowGuidancePopup(Properties.Resources.tooltip_기울기, _tiltGuidanceBounds);
                return;
            }

            if (_projectNoMetadataBounds.Contains(e.Location))
            {
                BeginResultMetadataEditing(_projectNoTextBox);
                return;
            }

            if (_adjustedByMetadataBounds.Contains(e.Location))
            {
                BeginResultMetadataEditing(_adjustedByTextBox);
                return;
            }

            if (targetReference.IsTargetHeightValue(e.Location))
            {
                EndResultMetadataEditing();
                BeginEditTargetHeight();
                return;
            }

            EndEditTargetHeight(true);
            EndResultMetadataEditing();

            if (zeroCalibration.HandleClick(e.Location))
            {
                ShowZeroCalibrationSettings();
                return;
            }

            if (sensorReadings.HandleClick(e.Location))
            {
                ConfigureBaumerPolling();

                if (measurement.IsReceiving && GlobalSettings.SensorType == SensorType.Baumer)
                {
                    _baumerPoller.Reset();
                    SendBaumerPollRequest();
                }

                pictureBox1.Invalidate(sensorReadings.Bounds);
                return;
            }

            bool wasReceiving = measurement.IsReceiving;

            if (measurement.HandleClick(e.Location))
            {
                if (measurement.LastAction == MeasurementAction.Reset)
                {
                    ResetSensorReadingValues();
                }
                else if (!wasReceiving && measurement.IsReceiving)
                {
                    _rxBuffer.Clear();
                    _baumerPoller.Reset();
                    _lastMeasurementSampleAt = DateTime.MinValue;
                    _lastSensorFrameReceivedAt = DateTime.MinValue;
                    levelingResult.ResetMeasurementData(true);
                    tiltView.Clear();
                    if (GlobalSettings.SensorType == SensorType.Simulator)
                    {
                        _isSimulationMode = true;
                        sensorReadings.SelectAll();
                        ConfigureBaumerPolling();
                        pictureBox1.Invalidate(sensorReadings.Bounds);
                    }

                    if (_isSimulationMode || TryOpenSerialPort())
                    {
                        StartMeasurementFrameLog("Recording");
                        _measurementSampleTimer.Start();
                        if (_isSimulationMode)
                        {
                            ResetSimulationValues();
                            _simulationTimer.Start();
                            simulationTimer_Tick(this, EventArgs.Empty);
                        }

                        SendBaumerPollRequest();
                    }
                    else
                    {
                        measurement.Stop();
                    }
                }
                else if (wasReceiving && !measurement.IsReceiving)
                {
            _measurementFrameLogger.Stop();
            _measurementSampleTimer.Stop();
            _simulationTimer.Stop();
            CloseSerialPort();
            _lastMeasurementSampleAt = DateTime.MinValue;
            levelingResult.ResetMeasurementData(false);
            adjustInstructions.ClearMeasurements();
            UpdateSystemStatus();
                }

                pictureBox1.Invalidate(measurement.Bounds);
                pictureBox1.Invalidate(_serialStatusBounds);
                pictureBox1.Invalidate(levelingResult.Bounds);
                return;
            }

            if (historyLog.HandleClick(e.Location, this))
            {
                pictureBox1.Invalidate(historyLog.Bounds);
            }
        }

        private void pictureBox1_MouseMove(object sender, MouseEventArgs e)
        {
            bool isMenu = _levelingMenuBounds.Contains(e.Location)
                || _flatnessMenuBounds.Contains(e.Location)
                || _historyMenuBounds.Contains(e.Location)
                || _dataMenuBounds.Contains(e.Location)
                || _alarmMenuBounds.Contains(e.Location)
                || _systemMenuBounds.Contains(e.Location)
                || GetPressedButton(e.Location) != PressedButtonKind.None;

            pictureBox1.Cursor = isMenu ? Cursors.Hand : Cursors.Default;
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

            if (measurement.ResetButtonBounds.Contains(location))
            {
                return PressedButtonKind.Reset;
            }

            if (_saveResultBounds.Contains(location))
            {
                return PressedButtonKind.SaveResult;
            }

            if (historyLog.ExportButtonBounds.Contains(location))
            {
                return PressedButtonKind.Export;
            }

            if (historyLog.ClearButtonBounds.Contains(location))
            {
                return PressedButtonKind.ClearHistory;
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

            Rectangle bounds = GetPressedButtonDrawBounds(_pressedButton);
            graphics.DrawImage(image, bounds);
        }

        private Image GetPressedButtonImage(PressedButtonKind button)
        {
            switch (button)
            {
                case PressedButtonKind.ZeroCal:
                    return Properties.Resources.ZeroCal_recording_on;
                case PressedButtonKind.Start:
                    if (_currentLanguage == DisplayLanguage.Korean)
                    {
                        return Properties.Resources.recording_start_on_kr;
                    }

                    return Properties.Resources.start_recording_on_en;
                case PressedButtonKind.Stop:
                    if (_currentLanguage == DisplayLanguage.Korean)
                    {
                        return Properties.Resources.recording_stop_on_kr;
                    }

                    return Properties.Resources.stop_recording_on_en;
                case PressedButtonKind.Reset:
                    return Properties.Resources.Reset_on;
                case PressedButtonKind.SaveResult:
                    return Properties.Resources.SaveResult_on;
                case PressedButtonKind.Export:
                    return Properties.Resources.Export_on;
                case PressedButtonKind.ClearHistory:
                    return Properties.Resources.ClearHistory_on;
                default:
                    return null;
            }
        }

        private Rectangle GetPressedButtonBounds(PressedButtonKind button)
        {
            switch (button)
            {
                case PressedButtonKind.ZeroCal:
                    return zeroCalibration.ButtonBounds;
                case PressedButtonKind.Start:
                    return measurement.StartButtonBounds;
                case PressedButtonKind.Stop:
                    return measurement.StopButtonBounds;
                case PressedButtonKind.Reset:
                    return measurement.ResetButtonBounds;
                case PressedButtonKind.SaveResult:
                    return _saveResultBounds;
                case PressedButtonKind.Export:
                    return historyLog.ExportButtonBounds;
                case PressedButtonKind.ClearHistory:
                    return historyLog.ClearButtonBounds;
                default:
                    return Rectangle.Empty;
            }
        }

        private Rectangle GetPressedButtonDrawBounds(PressedButtonKind button)
        {
            Rectangle bounds = GetPressedButtonBounds(button);

            if (button == PressedButtonKind.ZeroCal
                || button == PressedButtonKind.Start
                || button == PressedButtonKind.Stop
                || button == PressedButtonKind.Reset
                || button == PressedButtonKind.SaveResult
                || button == PressedButtonKind.Export
                || button == PressedButtonKind.ClearHistory)
            {
                return bounds;
            }

            return Rectangle.Inflate(bounds, 1, 1);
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

        private void SetMainImage(Image image)
        {
            if (pictureBox1.Image == image)
            {
                return;
            }

            pictureBox1.Image = image;
            pictureBox1.Size = image == null ? MainImageSize : image.Size;
            Size = pictureBox1.Size;
            pictureBox1.Invalidate();
        }

        private void BeginEditTargetHeight()
        {
            _isEditingTargetHeight = true;
            _targetHeightTextBox.Text = targetReference.TargetHeight.ToString("0.00", CultureInfo.InvariantCulture);
            _targetHeightTextBox.Visible = true;
            _targetHeightTextBox.BringToFront();
            _targetHeightTextBox.Focus();
            _targetHeightTextBox.SelectAll();
        }

        private void EndEditTargetHeight(bool commit)
        {
            if (!_isEditingTargetHeight)
            {
                return;
            }

            if (commit && TryParseDecimal(_targetHeightTextBox.Text, out double targetHeight))
            {
                targetReference.UpdateValue("TargetHeight", targetHeight);
                ApplyTargetReferenceToResult();

                if (levelingResult.HasResult)
                {
                    levelingResult.CalculateFromSensors(
                        levelingResult.LastAverageP1,
                        levelingResult.LastAverageP2,
                        levelingResult.LastAverageP3,
                        levelingResult.LastAverageP4);
                    ApplyLevelingResult(false);
                }
            }

            _isEditingTargetHeight = false;
            _targetHeightTextBox.Visible = false;
            pictureBox1.Focus();
            pictureBox1.Invalidate(targetReference.Bounds);
            pictureBox1.Invalidate(heightMap.Bounds);
        }

        private void targetHeightTextBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                EndEditTargetHeight(true);
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.Escape)
            {
                EndEditTargetHeight(false);
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
        }

        private void targetHeightTextBox_Leave(object sender, EventArgs e)
        {
            EndEditTargetHeight(true);
        }

        private void BeginResultMetadataEditing(TextBox textBox)
        {
            TextBox otherTextBox = textBox == _projectNoTextBox ? _adjustedByTextBox : _projectNoTextBox;

            otherTextBox.Visible = false;
            textBox.Visible = true;
            textBox.BringToFront();
            textBox.Focus();
            textBox.SelectionStart = textBox.Text.Length;
            textBox.SelectionLength = 0;
            pictureBox1.Invalidate(_projectNoMetadataBounds);
            pictureBox1.Invalidate(_adjustedByMetadataBounds);
        }

        private void EndResultMetadataEditing()
        {
            bool shouldInvalidate = _projectNoTextBox.Visible || _adjustedByTextBox.Visible;

            _projectNoTextBox.Visible = false;
            _adjustedByTextBox.Visible = false;

            if (shouldInvalidate)
            {
                pictureBox1.Invalidate(_projectNoMetadataBounds);
                pictureBox1.Invalidate(_adjustedByMetadataBounds);
            }
        }

        private void resultMetadataTextBox_Leave(object sender, EventArgs e)
        {
            EndResultMetadataEditing();
        }

        private void resultMetadataTextBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Escape)
            {
                EndResultMetadataEditing();
                pictureBox1.Focus();
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
        }

        private void DrawResultMetadata(Graphics graphics)
        {
            using (Font font = new Font(Font.FontFamily, 9F, FontStyle.Bold))
            {
                if (!_projectNoTextBox.Visible)
                {
                    DrawMetadataText(graphics, _projectNoTextBox.Text, font, new Rectangle(1693, 653, 207, 20));
                }

                if (!_adjustedByTextBox.Visible)
                {
                    DrawMetadataText(graphics, _adjustedByTextBox.Text, font, new Rectangle(1693, 684, 207, 20));
                }
            }
        }

        private void DrawMetadataText(Graphics graphics, string text, Font font, Rectangle rect)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            using (Brush brush = new SolidBrush(Color.White))
            using (StringFormat format = new StringFormat())
            {
                format.Alignment = StringAlignment.Near;
                format.LineAlignment = StringAlignment.Center;
                format.Trimming = StringTrimming.EllipsisCharacter;
                format.FormatFlags = StringFormatFlags.NoWrap;

                graphics.DrawString(text, font, brush, rect, format);
            }
        }

        private bool TryParseDecimal(string text, out double value)
        {
            return double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out value)
                || double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
        }

        private void ApplyTargetReferenceToResult()
        {
            levelingResult.UpdateReference(targetReference.TargetHeight, targetReference.Tolerance);
            heightMap.UpdateScaleTarget(targetReference.TargetHeight);
        }

        private void ShowGuidancePopup(Image image, Rectangle iconBounds)
        {
            FormGuidancePopup popup = new FormGuidancePopup(image);
            Point popupLocation = pictureBox1.PointToScreen(new Point(iconBounds.Left, iconBounds.Bottom + 4));
            Screen screen = Screen.FromControl(this);

            if (popupLocation.X + popup.Width > screen.WorkingArea.Right)
            {
                popupLocation.X = screen.WorkingArea.Right - popup.Width;
            }

            if (popupLocation.Y + popup.Height > screen.WorkingArea.Bottom)
            {
                popupLocation.Y = pictureBox1.PointToScreen(new Point(iconBounds.Right + 4, iconBounds.Top)).Y;
            }

            popup.Location = popupLocation;
            popup.Show(this);
        }

        private void SaveCurrentScreenAsPdf()
        {
            string fileName;

            using (SaveFileDialog dialog = new SaveFileDialog())
            {
                dialog.Title = "Save Result";
                dialog.Filter = "PDF Files (*.pdf)|*.pdf|All Files (*.*)|*.*";
                dialog.FileName = "LevelingResult_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".pdf";
                dialog.DefaultExt = "pdf";
                dialog.AddExtension = true;

                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                fileName = dialog.FileName;
            }

            try
            {
                PrepareScreenForCapture();

                using (Bitmap screenshot = CaptureCurrentClientArea())
                {
                    PdfImageWriter.SaveBitmapAsPdf(screenshot, fileName);
                }

                MessageBox.Show(this, "PDF 저장이 완료되었습니다.", "Save Result", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "PDF 저장 중 오류가 발생했습니다." + Environment.NewLine + ex.Message, "Save Result", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void PrepareScreenForCapture()
        {
            Form owner = FindForm();

            if (owner != null)
            {
                if (owner.WindowState == FormWindowState.Minimized)
                {
                    owner.WindowState = FormWindowState.Normal;
                }

                owner.Activate();
                owner.Refresh();
            }

            Refresh();
            pictureBox1.Refresh();
            Application.DoEvents();
            FlushDesktopWindowManager();
            System.Threading.Thread.Sleep(ScreenCaptureSettleDelayMilliseconds);
            Application.DoEvents();

            if (owner != null)
            {
                owner.Refresh();
            }

            Refresh();
            pictureBox1.Refresh();
            FlushDesktopWindowManager();
        }

        private static void FlushDesktopWindowManager()
        {
            try
            {
                DwmFlush();
            }
            catch (DllNotFoundException)
            {
            }
            catch (EntryPointNotFoundException)
            {
            }
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmFlush();

        private Bitmap CaptureCurrentClientArea()
        {
            Bitmap bitmap = new Bitmap(ClientSize.Width, ClientSize.Height);

            using (Graphics graphics = Graphics.FromImage(bitmap))
            {
                graphics.CopyFromScreen(PointToScreen(Point.Empty), Point.Empty, ClientSize);
            }

            return bitmap;
        }

        private void serialPort_DataReceived(object sender, SerialDataReceivedEventArgs e)
        {
            if (_isClosing || !_serialPort.IsOpen)
            {
                return;
            }

            if (GlobalSettings.SensorType == SensorType.Baumer)
            {
                byte[] receivedBytes;

                try
                {
                    int length = _serialPort.BytesToRead;
                    receivedBytes = new byte[length];
                    int read = _serialPort.Read(receivedBytes, 0, receivedBytes.Length);

                    if (read != receivedBytes.Length)
                    {
                        Array.Resize(ref receivedBytes, read);
                    }
                }
                catch (ObjectDisposedException)
                {
                    return;
                }
                catch (InvalidOperationException)
                {
                    return;
                }

                if (_isClosing || IsDisposed || !IsHandleCreated)
                {
                    return;
                }

                try
                {
                    BeginInvoke(new Action(() => ProcessBaumerReceivedBytes(receivedBytes)));
                }
                catch (ObjectDisposedException)
                {
                }
                catch (InvalidOperationException)
                {
                }

                return;
            }

            string receivedText;

            try
            {
                receivedText = _serialPort.ReadExisting();
            }
            catch (ObjectDisposedException)
            {
                return;
            }
            catch (InvalidOperationException)
            {
                return;
            }

            if (_isClosing || IsDisposed || !IsHandleCreated)
            {
                return;
            }

            try
            {
                BeginInvoke(new Action(() => ProcessReceivedText(receivedText)));
            }
            catch (ObjectDisposedException)
            {
            }
            catch (InvalidOperationException)
            {
            }
        }

        private void ProcessBaumerReceivedBytes(byte[] receivedBytes)
        {
            if (_isClosing || !measurement.IsReceiving)
            {
                return;
            }

            if (_baumerPoller.AppendReceivedBytes(receivedBytes, out int channelIndex, out double distance, out SerialSensorFrame frame))
            {
                ApplyBaumerReading(channelIndex, distance, frame);
            }
        }

        private void ApplyBaumerReading(int channelIndex, double distance, SerialSensorFrame completeFrame)
        {
            if (channelIndex < 0)
            {
                return;
            }

            SerialSensorFrame liveFrame = CreateLiveFrameWithUpdatedChannel(channelIndex, distance);
            _lastLiveSensorFrame = liveFrame;
            _lastSensorFrameReceivedAt = DateTime.Now;

            if (completeFrame != null)
            {
                _measurementFrameLogger.WriteFrame(completeFrame);
            }

            SerialSensorFrame calibratedFrame = zeroCalibration.ApplyOffsets(liveFrame);
            ApplyCalibratedDisplay(calibratedFrame);
            UpdateSystemStatus();

            if (HasAllValidValues(calibratedFrame))
            {
                TryCaptureMeasurementSample(calibratedFrame);
            }
        }

        private SerialSensorFrame CreateLiveFrameWithUpdatedChannel(int channelIndex, double distance)
        {
            double p1 = _lastLiveSensorFrame != null ? _lastLiveSensorFrame.P1 : sensorReadings.Points["P1"].Value;
            double p2 = _lastLiveSensorFrame != null ? _lastLiveSensorFrame.P2 : sensorReadings.Points["P2"].Value;
            double p3 = _lastLiveSensorFrame != null ? _lastLiveSensorFrame.P3 : sensorReadings.Points["P3"].Value;
            double p4 = _lastLiveSensorFrame != null ? _lastLiveSensorFrame.P4 : sensorReadings.Points["P4"].Value;

            switch (channelIndex)
            {
                case 0:
                    p1 = distance;
                    break;
                case 1:
                    p2 = distance;
                    break;
                case 2:
                    p3 = distance;
                    break;
                case 3:
                    p4 = distance;
                    break;
            }

            return SerialSensorFrame.Create(p1, p2, p3, p4);
        }

        private void ResetSensorReadingValues()
        {
            _lastLiveSensorFrame = SerialSensorFrame.Create(double.NaN, double.NaN, double.NaN, double.NaN);
            _lastSensorFrameReceivedAt = DateTime.MinValue;
            _lastMeasurementSampleAt = DateTime.MinValue;
            _rxBuffer.Clear();
            _baumerPoller.Reset();
            levelingResult.ResetMeasurementData(true);
            tiltView.Clear();

            sensorReadings.UpdateValue("P1", double.NaN);
            sensorReadings.UpdateValue("P2", double.NaN);
            sensorReadings.UpdateValue("P3", double.NaN);
            sensorReadings.UpdateValue("P4", double.NaN);

            heightMap.UpdateValue("P1", double.NaN);
            heightMap.UpdateValue("P2", double.NaN);
            heightMap.UpdateValue("P3", double.NaN);
            heightMap.UpdateValue("P4", double.NaN);
            adjustInstructions.ClearMeasurements();

            UpdateSystemStatus();
            pictureBox1.Invalidate(sensorReadings.Bounds);
            pictureBox1.Invalidate(heightMap.Bounds);
            pictureBox1.Invalidate(levelingResult.Bounds);
            pictureBox1.Invalidate(tiltView.Bounds);
            pictureBox1.Invalidate(adjustInstructions.Bounds);
        }

        private void ProcessReceivedText(string receivedText)
        {
            if (_isClosing)
            {
                return;
            }

            _rxBuffer.Append(receivedText);

            while (true)
            {
                string bufferText = _rxBuffer.ToString();
                int lineEnd = bufferText.IndexOf('\n');

                if (lineEnd < 0)
                {
                    break;
                }

                string frameText = bufferText.Substring(0, lineEnd).TrimEnd('\r', '\n');
                _rxBuffer.Remove(0, lineEnd + 1);

                if (!measurement.IsReceiving)
                {
                    continue;
                }

                if (SerialSensorFrame.TryParse(frameText, out SerialSensorFrame frame))
                {
                    ApplySensorFrame(frame);
                }
            }
        }

        private void ApplySensorFrame(SerialSensorFrame frame)
        {
            _lastSensorFrameReceivedAt = DateTime.Now;
            _lastLiveSensorFrame = frame;
            _measurementFrameLogger.WriteFrame(frame);
            SerialSensorFrame calibratedFrame = zeroCalibration.ApplyOffsets(frame);

            sensorReadings.UpdateValue("P1", calibratedFrame.P1);
            sensorReadings.UpdateValue("P2", calibratedFrame.P2);
            sensorReadings.UpdateValue("P3", calibratedFrame.P3);
            sensorReadings.UpdateValue("P4", calibratedFrame.P4);

            heightMap.UpdateValue("P1", calibratedFrame.P1);
            heightMap.UpdateValue("P2", calibratedFrame.P2);
            heightMap.UpdateValue("P3", calibratedFrame.P3);
            heightMap.UpdateValue("P4", calibratedFrame.P4);

            pictureBox1.Invalidate(sensorReadings.Bounds);
            pictureBox1.Invalidate(heightMap.Bounds);
            UpdateSystemStatus();
            TryCaptureMeasurementSample(calibratedFrame);
        }

        private void measurementSampleTimer_Tick(object sender, EventArgs e)
        {
            SendBaumerPollRequest();
            UpdateSystemStatus();
        }

        private void SendBaumerPollRequest()
        {
            if (_isClosing
                || _isSimulationMode
                || GlobalSettings.SensorType != SensorType.Baumer
                || !measurement.IsReceiving
                || !_serialPort.IsOpen)
            {
                return;
            }

            try
            {
                _baumerPoller.SendNextRequest(_serialPort);
            }
            catch (InvalidOperationException)
            {
            }
            catch (TimeoutException)
            {
            }
        }

        private void ConfigureBaumerPolling()
        {
            _baumerPoller.SetTarget(sensorReadings.SelectedChannel);
        }

        private void TryCaptureMeasurementSample(SerialSensorFrame frame)
        {
            if (!measurement.IsReceiving)
            {
                return;
            }

            if (double.IsNaN(frame.P1)
                || double.IsNaN(frame.P2)
                || double.IsNaN(frame.P3)
                || double.IsNaN(frame.P4))
            {
                return;
            }

            DateTime now = DateTime.Now;

            if (_lastMeasurementSampleAt != DateTime.MinValue
                && (now - _lastMeasurementSampleAt).TotalMilliseconds < 90)
            {
                return;
            }

            _lastMeasurementSampleAt = now;

            if (!levelingResult.AddSample(frame.P1, frame.P2, frame.P3, frame.P4))
            {
                return;
            }

            ApplyLevelingResult(true);
        }

        private void ApplyLevelingResult(bool addHistory)
        {
            tiltView.UpdateValue("TiltX", levelingResult.TiltX);
            tiltView.UpdateValue("TiltY", levelingResult.TiltY);

            adjustInstructions.UpdateMeasurements(
                levelingResult.LastAverageP1,
                levelingResult.LastAverageP2,
                levelingResult.LastAverageP3,
                levelingResult.LastAverageP4,
                levelingResult.HeightAvg);

            bool shouldAddHistory = addHistory
                && measurement.IsReceiving
                && levelingResult.HasResult;

            if (shouldAddHistory)
            {
                historyLog.Add(levelingResult, "-");
            }

            pictureBox1.Invalidate(levelingResult.Bounds);
            pictureBox1.Invalidate(tiltView.Bounds);
            pictureBox1.Invalidate(adjustInstructions.Bounds);

            if (shouldAddHistory)
            {
                pictureBox1.Invalidate(historyLog.Bounds);
            }
        }

        private static bool HasAllValidValues(SerialSensorFrame frame)
        {
            return frame != null
                && !double.IsNaN(frame.P1)
                && !double.IsNaN(frame.P2)
                && !double.IsNaN(frame.P3)
                && !double.IsNaN(frame.P4);
        }

        private void ToggleSimulationMode()
        {
            _isSimulationMode = !_isSimulationMode;

            if (_isSimulationMode)
            {
                Text = ApplicationVersion.MainFormTitle + " [Simulation]";
                _lastSensorFrameReceivedAt = DateTime.MinValue;
                ResetSimulationValues();

                if (measurement.IsReceiving)
                {
                    _simulationTimer.Start();
                    simulationTimer_Tick(this, EventArgs.Empty);
                }
            }
            else
            {
                Text = ApplicationVersion.MainFormTitle;
                _simulationTimer.Stop();

                if (!_serialPort.IsOpen)
                {
                    _lastSensorFrameReceivedAt = DateTime.MinValue;
                }
            }

            UpdateSystemStatus();
            pictureBox1.Invalidate(_serialStatusBounds);
        }

        private void simulationTimer_Tick(object sender, EventArgs e)
        {
            ApplySimulationFrame(CreateSimulationFrame());
        }

        private void ApplySimulationFrame(SerialSensorFrame frame)
        {
            _lastSensorFrameReceivedAt = DateTime.Now;
            _lastLiveSensorFrame = frame;
            _measurementFrameLogger.WriteFrame(frame);
            SerialSensorFrame calibratedFrame = zeroCalibration.ApplyOffsets(frame);

            sensorReadings.UpdateValue("P1", calibratedFrame.P1);
            sensorReadings.UpdateValue("P2", calibratedFrame.P2);
            sensorReadings.UpdateValue("P3", calibratedFrame.P3);
            sensorReadings.UpdateValue("P4", calibratedFrame.P4);

            heightMap.UpdateValue("P1", calibratedFrame.P1);
            heightMap.UpdateValue("P2", calibratedFrame.P2);
            heightMap.UpdateValue("P3", calibratedFrame.P3);
            heightMap.UpdateValue("P4", calibratedFrame.P4);

            UpdateSystemStatus();
            TryCaptureMeasurementSample(calibratedFrame);
            pictureBox1.Invalidate(sensorReadings.Bounds);
            pictureBox1.Invalidate(heightMap.Bounds);
        }

        private void ResetSimulationValues()
        {
            _simulationStartedAt = DateTime.Now;
        }

        private SerialSensorFrame CreateSimulationFrame()
        {
            if (_simulationStartedAt == DateTime.MinValue)
            {
                ResetSimulationValues();
            }

            double phaseSeconds = (DateTime.Now - _simulationStartedAt).TotalSeconds
                % (SimulationOkSeconds + SimulationRejectSeconds);

            if (phaseSeconds < SimulationOkSeconds)
            {
                return CreateOkSimulationFrame(phaseSeconds);
            }

            return CreateRejectSimulationFrame(phaseSeconds - SimulationOkSeconds);
        }

        private SerialSensorFrame CreateOkSimulationFrame(double phaseSeconds)
        {
            double baseHeight = targetReference.TargetHeight;
            double wave = Math.Sin(phaseSeconds * Math.PI) * 0.015;

            return SerialSensorFrame.Create(
                RoundSimulationValue(baseHeight + wave + NextSimulationJitter(0.010)),
                RoundSimulationValue(baseHeight - wave + NextSimulationJitter(0.010)),
                RoundSimulationValue(baseHeight + (wave * 0.5) + NextSimulationJitter(0.010)),
                RoundSimulationValue(baseHeight - (wave * 0.5) + NextSimulationJitter(0.010)));
        }

        private SerialSensorFrame CreateRejectSimulationFrame(double phaseSeconds)
        {
            double baseHeight = targetReference.TargetHeight;
            bool invert = ((int)(phaseSeconds / 2.5)) % 2 == 1;
            double low = invert ? 0.45 : -0.45;
            double high = invert ? -0.45 : 0.45;

            return SerialSensorFrame.Create(
                RoundSimulationValue(baseHeight + low + NextSimulationJitter(0.025)),
                RoundSimulationValue(baseHeight + high + NextSimulationJitter(0.025)),
                RoundSimulationValue(baseHeight + low + NextSimulationJitter(0.025)),
                RoundSimulationValue(baseHeight + high + NextSimulationJitter(0.025)));
        }

        private double NextSimulationJitter(double range)
        {
            return (_simulationRandom.NextDouble() * 2.0 - 1.0) * range;
        }

        private static double RoundSimulationValue(double value)
        {
            return Math.Round(value, 3);
        }

        private void ShowZeroCalibrationSettings()
        {
            try
            {
                SharedZeroCalibration.ApplyTo(zeroCalibration);
                bool hasLiveValues = IsLiveSensorAvailable();
                SerialSensorFrame liveFrame = hasLiveValues
                    ? _lastLiveSensorFrame
                    : SerialSensorFrame.Create(0.0, 0.0, 0.0, 0.0);

                using (var dialog = new FormZeroCalibrationSettings(liveFrame, hasLiveValues, zeroCalibration, GetZeroCalibrationLiveFrame))
                {
                    if (dialog.ShowDialog(this) != DialogResult.OK)
                    {
                        return;
                    }

                    zeroCalibration.SetOffsets(
                        dialog.P1Offset,
                        dialog.P2Offset,
                        dialog.P3Offset,
                        dialog.P4Offset,
                        dialog.P5Offset,
                        dialog.P6Offset);
                    SharedZeroCalibration.UpdateFrom(zeroCalibration);
                }

                pictureBox1.Invalidate(zeroCalibration.Bounds);

                if (hasLiveValues)
                {
                    ApplyCalibratedDisplay(zeroCalibration.ApplyOffsets(_lastLiveSensorFrame));
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Zero Calibration 오류", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private bool IsLiveSensorAvailable()
        {
            return (_serialPort.IsOpen || _isSimulationMode)
                && _lastLiveSensorFrame != null
                && _lastSensorFrameReceivedAt != DateTime.MinValue
                && (DateTime.Now - _lastSensorFrameReceivedAt).TotalMilliseconds <= 2000;
        }

        private SerialSensorFrame GetZeroCalibrationLiveFrame()
        {
            return IsLiveSensorAvailable() ? _lastLiveSensorFrame : null;
        }

        private void ApplyCalibratedDisplay(SerialSensorFrame calibratedFrame)
        {
            sensorReadings.UpdateValue("P1", calibratedFrame.P1);
            sensorReadings.UpdateValue("P2", calibratedFrame.P2);
            sensorReadings.UpdateValue("P3", calibratedFrame.P3);
            sensorReadings.UpdateValue("P4", calibratedFrame.P4);

            heightMap.UpdateValue("P1", calibratedFrame.P1);
            heightMap.UpdateValue("P2", calibratedFrame.P2);
            heightMap.UpdateValue("P3", calibratedFrame.P3);
            heightMap.UpdateValue("P4", calibratedFrame.P4);

            pictureBox1.Invalidate(sensorReadings.Bounds);
            pictureBox1.Invalidate(heightMap.Bounds);
        }

        private void ShowSerialSettings()
        {
            bool wasConnected = _serialPort.IsOpen || _isSimulationMode;

            using (var dialog = new FormSerialSettings(GlobalSettings.SensorType, _portName, _baudRate, wasConnected))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                if (wasConnected)
                {
                    _measurementFrameLogger.Stop();
                    CloseSerialPort();
                    measurement.Stop();
                    _measurementSampleTimer.Stop();
                    _simulationTimer.Stop();
                    _lastMeasurementSampleAt = DateTime.MinValue;
                    _lastSensorFrameReceivedAt = DateTime.MinValue;
                    UpdateSystemStatus();
                    pictureBox1.Invalidate(measurement.Bounds);
                    pictureBox1.Invalidate(_serialStatusBounds);
                    return;
                }

                GlobalSettings.SensorType = dialog.SensorType;
                _portName = dialog.PortName;
                _baudRate = dialog.BaudRate;
                _isSimulationMode = GlobalSettings.SensorType == SensorType.Simulator;
                _lastSensorFrameReceivedAt = DateTime.MinValue;
                ResetSimulationValues();
                UpdateSystemStatus();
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
            if (SystemStatus.IsCommunicationOwnedByOther(SystemStatusOwner.Recording))
            {
                throw new InvalidOperationException("Flatness 화면에서 통신이 연결되어 있습니다.\r\n통신 연결을 종료한 후 다시 시도하세요.");
            }

            if (GlobalSettings.SensorType == SensorType.Simulator)
            {
                _isSimulationMode = true;
                SystemStatus.AcquireCommunication(SystemStatusOwner.Recording);
                return;
            }

            if (string.IsNullOrWhiteSpace(_portName))
            {
                throw new InvalidOperationException("통신포트를 설정하세요.");
            }

            if (_serialPort.IsOpen)
            {
                SystemStatus.AcquireCommunication(SystemStatusOwner.Recording);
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
            SystemStatus.AcquireCommunication(SystemStatusOwner.Recording);
        }

        private void UpdateSystemStatus()
        {
            bool isCommunicating = (_serialPort.IsOpen || _isSimulationMode)
                && _lastSensorFrameReceivedAt != DateTime.MinValue
                && (DateTime.Now - _lastSensorFrameReceivedAt).TotalMilliseconds <= 2000;

            bool isConnected = _serialPort.IsOpen || _isSimulationMode;
            systemStatus.UpdateStatus(isCommunicating, isCommunicating, isConnected);
            pictureBox1.Invalidate(systemStatus.Bounds);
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
                _lastSensorFrameReceivedAt = DateTime.MinValue;
                SystemStatus.ReleaseCommunication(SystemStatusOwner.Recording);

                if (systemStatus != null && pictureBox1 != null && !pictureBox1.IsDisposed)
                {
                    UpdateSystemStatus();
                }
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

        private enum DisplayLanguage
        {
            Korean,
            English
        }

        private enum PressedButtonKind
        {
            None,
            ZeroCal,
            Start,
            Stop,
            Reset,
            SaveResult,
            Export,
            ClearHistory
        }
    }
}




