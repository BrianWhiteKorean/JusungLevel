using System;
using System.Drawing;
using System.IO.Ports;
using System.Windows.Forms;
using JusungLevel_V2.Classes;
using JusungLevel_V2.Classes.Flatness;
using JusungLevel_V2.Classes.Recording;
using FlatnessHistoryLog = JusungLevel_V2.Classes.Flatness.HistoryLog;
using FlatnessMeasurement = JusungLevel_V2.Classes.Flatness.Measurement;

namespace JusungLevel_V2
{
    public partial class UcFlatness : UserControl
    {
        private readonly DisplayRect _displayRect = new DisplayRect();
        private readonly Timer _clockTimer;
        private readonly Timer _pressedButtonTimer;
        private readonly Timer _measurementResultTimer;
        private readonly SensorCommunicationController _sensorCommunication;
        private readonly MeasurementFrameLogger _measurementFrameLogger = new MeasurementFrameLogger();
        private readonly double[] _measurementSums = new double[6];
        private readonly double[] _measurementMins = new double[6];
        private readonly double[] _measurementMaxes = new double[6];
        private const float SystemTimeFontSize = 12F;
        private readonly ZeroCalibrationModule zeroCalibration;
        private readonly SensorQuantityPanel sensorQuantityPanel;
        private readonly FlatnessMeasurement measurement;
        private readonly MeasurementResult measurementResult;
        private readonly SensorInputValues sensorInputValues;
        private readonly HorizontalFlatnessGraph horizontalFlatnessGraph;
        private readonly MainDiskFlatnessGraph mainDiskFlatnessGraph;
        private readonly AnalysisValues analysisValues;
        private readonly SystemStatus systemStatus;
        private readonly FlatnessHistoryLog historyLog;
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
        private readonly Rectangle _saveDataBounds = RectHelper.FromLTRB(1550, 837, 1900, 877);
        private readonly Rectangle _projectNoMetadataBounds = RectHelper.FromLTRB(1628, 888, 1900, 915);
        private readonly Rectangle _inspectorMetadataBounds = RectHelper.FromLTRB(1628, 919, 1900, 945);
        private readonly Rectangle _tempMetadataBounds = RectHelper.FromLTRB(1628, 950, 1900, 976);
        private readonly Rectangle _mainDiskGuidanceBoundsKr = RectHelper.FromLTRB(950, 570, 980, 597);
        private readonly Rectangle _mainDiskGuidanceBoundsEn = RectHelper.FromLTRB(990, 571, 1020, 594);
        private TextBox _projectNoTextBox;
        private TextBox _inspectorTextBox;
        private TextBox _tempTextBox;
        private string _portName = "COM1";
        private int _baudRate = 9600;
        private bool _isSimulationMode;
        private bool _isClosing;
        private bool _isKorean = true;
        private PressedButtonKind _pressedButton = PressedButtonKind.None;
        private SerialSensorFrame _lastLiveSensorFrame;
        private DateTime _lastSensorFrameReceivedAt = DateTime.MinValue;
        private int _measurementValueCount;

        public event EventHandler LevelingRequested;
        public event EventHandler FlatnessRequested;

        public bool IsCommunicationConnected
        {
            get { return _sensorCommunication != null && _sensorCommunication.IsConnected; }
        }

        public UcFlatness()
        {
            InitializeComponent();
            _sensorCommunication = new SensorCommunicationController(this, SystemStatusOwner.Flatness);
            _sensorCommunication.FrameReceived += sensorCommunication_FrameReceived;
            zeroCalibration = new ZeroCalibrationModule(120, 50, 386, 165);
            zeroCalibration.SetButtonBounds(RectHelper.FromLTRB(130, 94, 376, 135));
            SharedZeroCalibration.ApplyTo(zeroCalibration);
            sensorQuantityPanel = new SensorQuantityPanel(120, 176);
            measurement = new FlatnessMeasurement(395, 50, 635, 235);
            measurementResult = new MeasurementResult(645, 50, 1909, 235);
            horizontalFlatnessGraph = new HorizontalFlatnessGraph(395, 246, 1530, 553);
            mainDiskFlatnessGraph = new MainDiskFlatnessGraph(790, 565, 1530, 820);
            analysisValues = new AnalysisValues(1540, 246, 1909, 516);
            sensorInputValues = new SensorInputValues(120, 565, 780, 820);
            systemStatus = new SystemStatus(1540, 668, 1909, 775, SystemStatusOwner.Flatness);
            historyLog = new FlatnessHistoryLog(120, 829, 1540, 990);

            SetMainImage(Properties.Resources._02_flatness_kr_1);
            pictureBox1.Paint += pictureBox1_Paint;
            pictureBox1.MouseDown += pictureBox1_MouseDown;
            pictureBox1.MouseClick += pictureBox1_MouseClick;
            pictureBox1.MouseLeave += pictureBox1_MouseLeave;
            pictureBox1.MouseMove += pictureBox1_MouseMove;
            Disposed += UcFlatness_Disposed;
            ConfigureDataStorageEditors();

            _clockTimer = new Timer();
            _clockTimer.Interval = 1000;
            _clockTimer.Tick += clockTimer_Tick;
            _clockTimer.Start();

            _pressedButtonTimer = new Timer();
            _pressedButtonTimer.Interval = 120;
            _pressedButtonTimer.Tick += pressedButtonTimer_Tick;

            _measurementResultTimer = new Timer();
            _measurementResultTimer.Interval = 1000;
            _measurementResultTimer.Tick += measurementResultTimer_Tick;
            ResetMeasurementAccumulation();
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
            _measurementResultTimer.Stop();
            _measurementResultTimer.Dispose();
            _measurementFrameLogger.Dispose();
            _sensorCommunication.Dispose();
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
            mainDiskFlatnessGraph.Draw(e.Graphics);
            analysisValues.Draw(e.Graphics);
            sensorInputValues.Draw(e.Graphics);
            systemStatus.Draw(e.Graphics, Font);
            historyLog.Draw(e.Graphics);
            measurement.Draw(e.Graphics, Font);
            DrawDataStorageMetadata(e.Graphics);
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
            if (_saveDataBounds.Contains(e.Location))
            {
                EndDataStorageEditing();
                SaveCurrentScreenAsPdf();
                return;
            }

            if (_projectNoMetadataBounds.Contains(e.Location))
            {
                BeginDataStorageEditing(_projectNoTextBox);
                return;
            }

            if (_inspectorMetadataBounds.Contains(e.Location))
            {
                BeginDataStorageEditing(_inspectorTextBox);
                return;
            }

            if (_tempMetadataBounds.Contains(e.Location))
            {
                BeginDataStorageEditing(_tempTextBox);
                return;
            }

            if (_levelingMenuBounds.Contains(e.Location))
            {
                EndDataStorageEditing();
                OnLevelingRequested();
                return;
            }

            if (_flatnessMenuBounds.Contains(e.Location))
            {
                EndDataStorageEditing();
                OnFlatnessRequested();
                return;
            }

            if (zeroCalibration.HandleClick(e.Location))
            {
                EndDataStorageEditing();
                ShowZeroCalibrationSettings();
                return;
            }

            bool wasMeasuring = measurement.IsMeasuring;

            if (measurement.HandleClick(e.Location))
            {
                ApplyMeasurementAction(wasMeasuring);
                pictureBox1.Invalidate(measurement.SpeedComboDropDownBounds);
                pictureBox1.Invalidate(measurement.Bounds);
                return;
            }

            if (measurementResult.HandleClick(e.Location))
            {
                ResetMeasurementAccumulation();
                pictureBox1.Invalidate(measurementResult.Bounds);
                return;
            }

            if (horizontalFlatnessGraph.HandleClick(e.Location))
            {
                pictureBox1.Invalidate(horizontalFlatnessGraph.Bounds);
                return;
            }

            if (GetMainDiskGuidanceBounds().Contains(e.Location))
            {
                EndDataStorageEditing();
                ShowGuidancePopup(Properties.Resources.tooltip_maindisk, GetMainDiskGuidanceBounds());
                return;
            }

            if (historyLog.HandleClick(e.Location, this))
            {
                EndDataStorageEditing();
                pictureBox1.Invalidate(historyLog.Bounds);
                return;
            }

            if (_koreanLanguageBounds.Contains(e.Location))
            {
                EndDataStorageEditing();
                _isKorean = true;
                sensorQuantityPanel.SetKorean(_isKorean);
                SetMainImage(Properties.Resources._02_flatness_kr_1);
                return;
            }

            if (_englishLanguageBounds.Contains(e.Location))
            {
                EndDataStorageEditing();
                _isKorean = false;
                sensorQuantityPanel.SetKorean(_isKorean);
                SetMainImage(Properties.Resources._02_flatness_en_1);
                return;
            }

            if (sensorQuantityPanel.IsClickable(e.Location))
            {
                if (IsCommunicationConnected)
                {
                    MessageBox.Show(this, "통신 중에는 센서 수량을 변경할 수 없습니다.", "Sensor Count", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                sensorQuantityPanel.HandleClick(e.Location);
                horizontalFlatnessGraph.SetVisibleSensorCount(sensorQuantityPanel.SensorCount);
                sensorInputValues.SetVisibleSensorCount(sensorQuantityPanel.SensorCount);
                pictureBox1.Invalidate(horizontalFlatnessGraph.Bounds);
                pictureBox1.Invalidate(mainDiskFlatnessGraph.Bounds);
                pictureBox1.Invalidate(sensorInputValues.Bounds);
                pictureBox1.Invalidate(sensorQuantityPanel.Bounds);
                return;
            }

            if (_serialSettingsBounds.Contains(e.Location))
            {
                EndDataStorageEditing();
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
                || _saveDataBounds.Contains(e.Location)
                || _projectNoMetadataBounds.Contains(e.Location)
                || _inspectorMetadataBounds.Contains(e.Location)
                || _tempMetadataBounds.Contains(e.Location)
                || zeroCalibration.ButtonBounds.Contains(e.Location)
                || measurement.IsClickable(e.Location)
                || measurementResult.IsClickable(e.Location)
                || horizontalFlatnessGraph.IsClickable(e.Location)
                || GetMainDiskGuidanceBounds().Contains(e.Location)
                || historyLog.IsClickable(e.Location)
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

        private void measurementResultTimer_Tick(object sender, EventArgs e)
        {
            UpdateMeasurementAverage();
        }

        private void ApplyMeasurementAction(bool wasMeasuring)
        {
            switch (measurement.LastAction)
            {
                case FlatnessMeasurementAction.Start:
                    if (!wasMeasuring)
                    {
                        StartMeasurement();
                    }
                    break;
                case FlatnessMeasurementAction.Stop:
                    if (wasMeasuring)
                    {
                        StopMeasurementAndEvaluate();
                    }
                    break;
            }
        }

        private void StartMeasurement()
        {
            ResetMeasurementAccumulation();
            _lastLiveSensorFrame = null;
            _lastSensorFrameReceivedAt = DateTime.MinValue;
            measurementResult.Clear();
            DateTime startedAt = DateTime.Now;
            horizontalFlatnessGraph.AutoScale = true;
            horizontalFlatnessGraph.BeginMeasurement(startedAt);
            mainDiskFlatnessGraph.BeginMeasurement(startedAt);
            pictureBox1.Invalidate(measurementResult.Bounds);
            pictureBox1.Invalidate(horizontalFlatnessGraph.Bounds);
            pictureBox1.Invalidate(mainDiskFlatnessGraph.Bounds);

            try
            {
                _sensorCommunication.Configure(_portName, _baudRate);
                StartMeasurementFrameLog("Flatness");
                _sensorCommunication.Start(sensorInputValues.VisibleSensorCount, measurement.SelectedIntervalMilliseconds);
                _isSimulationMode = _sensorCommunication.IsSimulationMode;
                _measurementResultTimer.Start();
                UpdateSystemStatus();
                pictureBox1.Invalidate(_serialStatusBounds);
            }
            catch (Exception ex)
            {
                _measurementFrameLogger.Stop();
                measurement.Stop();
                _measurementResultTimer.Stop();
                MessageBox.Show(this, ex.Message, "통신 설정 오류", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                UpdateSystemStatus();
                pictureBox1.Invalidate(measurement.Bounds);
                pictureBox1.Invalidate(_serialStatusBounds);
            }
        }

        private void StopMeasurementAndEvaluate()
        {
            _measurementResultTimer.Stop();
            _measurementFrameLogger.Stop();
            _sensorCommunication.Stop();
            _isSimulationMode = false;
            EvaluateMeasurementResult();
            UpdateSystemStatus();
            pictureBox1.Invalidate(_serialStatusBounds);
        }

        private void sensorCommunication_FrameReceived(object sender, SensorFrameReceivedEventArgs e)
        {
            _measurementFrameLogger.WriteFrame(e.Frame);
            _lastLiveSensorFrame = e.Frame;
            _lastSensorFrameReceivedAt = DateTime.Now;
            SerialSensorFrame calibratedFrame = zeroCalibration.ApplyOffsets(e.Frame);
            ApplyFlatnessSensorFrame(calibratedFrame);
        }

        private void ApplyFlatnessSensorFrame(SerialSensorFrame frame)
        {
            int sensorCount = sensorInputValues.VisibleSensorCount;

            for (int i = 0; i < 6; i++)
            {
                double value = i < sensorCount ? frame.GetValue(i + 1) : double.NaN;
                sensorInputValues.UpdateValue(i + 1, value);
            }

            AccumulateMeasurementFrame(frame, sensorCount);
            UpdateAnalysisValues();
            DateTime measuredAt = DateTime.Now;
            horizontalFlatnessGraph.AddSample(measuredAt, frame.P1, frame.P2, frame.P3, frame.P4, frame.P5, frame.P6);
            mainDiskFlatnessGraph.AddSample(measuredAt, frame.P1);
            UpdateMeasurementAverage();
            UpdateSystemStatus();

            pictureBox1.Invalidate(sensorInputValues.Bounds);
            pictureBox1.Invalidate(analysisValues.Bounds);
            pictureBox1.Invalidate(horizontalFlatnessGraph.Bounds);
            pictureBox1.Invalidate(mainDiskFlatnessGraph.Bounds);
        }

        private void AccumulateMeasurementFrame(SerialSensorFrame frame, int sensorCount)
        {
            for (int i = 0; i < sensorCount && i < 6; i++)
            {
                double value = frame.GetValue(i + 1);
                if (double.IsNaN(value))
                {
                    continue;
                }

                _measurementSums[i] += value;
                _measurementMins[i] = double.IsNaN(_measurementMins[i]) ? value : Math.Min(_measurementMins[i], value);
                _measurementMaxes[i] = double.IsNaN(_measurementMaxes[i]) ? value : Math.Max(_measurementMaxes[i], value);
                _measurementValueCount++;
            }
        }

        private void UpdateMeasurementAverage()
        {
            if (_measurementValueCount <= 0)
            {
                return;
            }

            double total = 0.0;
            for (int i = 0; i < _measurementSums.Length; i++)
            {
                total += _measurementSums[i];
            }

            measurementResult.UpdateAverage(total / _measurementValueCount);
            pictureBox1.Invalidate(measurementResult.Bounds);
        }

        private void EvaluateMeasurementResult()
        {
            if (_measurementValueCount <= 0)
            {
                return;
            }

            double total = 0.0;
            for (int i = 0; i < _measurementSums.Length; i++)
            {
                total += _measurementSums[i];
            }

            double average = total / _measurementValueCount;
            double mainDiskFlatness = HasMeasuredSensor(0) ? _measurementMaxes[0] - _measurementMins[0] : 0.0;
            double horizontalMin = double.MaxValue;
            double horizontalMax = double.MinValue;

            for (int i = 0; i < sensorInputValues.VisibleSensorCount && i < 6; i++)
            {
                if (!HasMeasuredSensor(i))
                {
                    continue;
                }

                horizontalMin = Math.Min(horizontalMin, _measurementMins[i]);
                horizontalMax = Math.Max(horizontalMax, _measurementMaxes[i]);
            }

            if (horizontalMin == double.MaxValue || horizontalMax == double.MinValue)
            {
                return;
            }

            double horizontalFlatness = horizontalMax - horizontalMin;
            string result = horizontalFlatness < 0.6 || mainDiskFlatness < 0.3 ? "OK" : "REJECT";
            measurementResult.UpdateValues(average, mainDiskFlatness, horizontalMin, horizontalMax, horizontalFlatness, result);
            historyLog.AddFromResult(
                measurementResult,
                GetMeasuredSensorValue(0),
                GetMeasuredSensorValue(1),
                GetMeasuredSensorValue(2),
                GetMeasuredSensorValue(3),
                GetMeasuredSensorValue(4),
                GetMeasuredSensorValue(5));

            pictureBox1.Invalidate(measurementResult.Bounds);
            pictureBox1.Invalidate(historyLog.Bounds);
        }

        private void ResetMeasurementAccumulation()
        {
            for (int i = 0; i < 6; i++)
            {
                _measurementSums[i] = 0.0;
                _measurementMins[i] = double.NaN;
                _measurementMaxes[i] = double.NaN;
            }

            _measurementValueCount = 0;
        }

        private void UpdateAnalysisValues()
        {
            analysisValues.UpdateValues(_measurementMins, _measurementMaxes, _measurementValueCount);
        }

        private bool HasMeasuredSensor(int index)
        {
            return index >= 0
                && index < 6
                && !double.IsNaN(_measurementMins[index])
                && !double.IsNaN(_measurementMaxes[index]);
        }

        private double GetMeasuredSensorValue(int index)
        {
            if (!HasMeasuredSensor(index))
            {
                return double.NaN;
            }

            return (_measurementMins[index] + _measurementMaxes[index]) / 2.0;
        }

        private void ConfigureDataStorageEditors()
        {
            _projectNoTextBox = CreateDataStorageTextBox(_projectNoMetadataBounds);
            _inspectorTextBox = CreateDataStorageTextBox(_inspectorMetadataBounds);
            _tempTextBox = CreateDataStorageTextBox(_tempMetadataBounds);

            _projectNoTextBox.Leave += dataStorageTextBox_Leave;
            _inspectorTextBox.Leave += dataStorageTextBox_Leave;
            _tempTextBox.Leave += dataStorageTextBox_Leave;
            _projectNoTextBox.KeyDown += dataStorageTextBox_KeyDown;
            _inspectorTextBox.KeyDown += dataStorageTextBox_KeyDown;
            _tempTextBox.KeyDown += dataStorageTextBox_KeyDown;

            pictureBox1.Controls.Add(_projectNoTextBox);
            pictureBox1.Controls.Add(_inspectorTextBox);
            pictureBox1.Controls.Add(_tempTextBox);
        }

        private TextBox CreateDataStorageTextBox(Rectangle bounds)
        {
            return new TextBox
            {
                BorderStyle = BorderStyle.None,
                BackColor = Color.FromArgb(17, 24, 40),
                ForeColor = Color.White,
                Font = new Font(Font.FontFamily, 9F, FontStyle.Bold),
                Location = new Point(bounds.Left + 2, bounds.Top + 4),
                Size = new Size(bounds.Width - 4, 18),
                Multiline = false,
                Visible = false
            };
        }

        private void BeginDataStorageEditing(TextBox textBox)
        {
            if (_projectNoTextBox != textBox)
            {
                _projectNoTextBox.Visible = false;
            }

            if (_inspectorTextBox != textBox)
            {
                _inspectorTextBox.Visible = false;
            }

            if (_tempTextBox != textBox)
            {
                _tempTextBox.Visible = false;
            }

            textBox.Visible = true;
            textBox.BringToFront();
            textBox.Focus();
            textBox.SelectionStart = textBox.Text.Length;
            textBox.SelectionLength = 0;
            InvalidateDataStorageMetadata();
        }

        private void EndDataStorageEditing()
        {
            bool shouldInvalidate = _projectNoTextBox.Visible || _inspectorTextBox.Visible || _tempTextBox.Visible;

            _projectNoTextBox.Visible = false;
            _inspectorTextBox.Visible = false;
            _tempTextBox.Visible = false;

            if (shouldInvalidate)
            {
                InvalidateDataStorageMetadata();
            }
        }

        private void dataStorageTextBox_Leave(object sender, EventArgs e)
        {
            EndDataStorageEditing();
        }

        private void dataStorageTextBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Escape)
            {
                EndDataStorageEditing();
                pictureBox1.Focus();
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
        }

        private void InvalidateDataStorageMetadata()
        {
            pictureBox1.Invalidate(_projectNoMetadataBounds);
            pictureBox1.Invalidate(_inspectorMetadataBounds);
            pictureBox1.Invalidate(_tempMetadataBounds);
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

        private Rectangle GetMainDiskGuidanceBounds()
        {
            return _isKorean ? _mainDiskGuidanceBoundsKr : _mainDiskGuidanceBoundsEn;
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

        private void DrawDataStorageMetadata(Graphics graphics)
        {
            using (Font font = new Font(Font.FontFamily, 9F, FontStyle.Bold))
            {
                if (!_projectNoTextBox.Visible)
                {
                    DrawMetadataText(graphics, _projectNoTextBox.Text, font, _projectNoMetadataBounds);
                }

                if (!_inspectorTextBox.Visible)
                {
                    DrawMetadataText(graphics, _inspectorTextBox.Text, font, _inspectorMetadataBounds);
                }

                if (!_tempTextBox.Visible)
                {
                    DrawMetadataText(graphics, _tempTextBox.Text, font, _tempMetadataBounds);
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

        private void SaveCurrentScreenAsPdf()
        {
            string fileName;

            using (SaveFileDialog dialog = new SaveFileDialog())
            {
                dialog.Title = "Save Flatness Data";
                dialog.Filter = "PDF Files (*.pdf)|*.pdf|All Files (*.*)|*.*";
                dialog.FileName = "FlatnessData_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".pdf";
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
                using (Bitmap screenshot = new Bitmap(ClientSize.Width, ClientSize.Height))
                {
                    DrawToBitmap(screenshot, new Rectangle(Point.Empty, ClientSize));
                    PdfImageWriter.SaveBitmapAsPdf(screenshot, fileName);
                }

                MessageBox.Show(this, "PDF 저장이 완료되었습니다.", "Save Flatness Data", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "PDF 저장 중 오류가 발생했습니다." + Environment.NewLine + ex.Message, "Save Flatness Data", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ShowZeroCalibrationSettings()
        {
            try
            {
                SharedZeroCalibration.ApplyTo(zeroCalibration);
                bool hasLiveValues = IsLiveSensorAvailable();
                SerialSensorFrame liveFrame = hasLiveValues
                    ? _lastLiveSensorFrame
                    : SerialSensorFrame.Create(0.0, 0.0, 0.0, 0.0, double.NaN, double.NaN);

                using (var dialog = new FormZeroCalibrationSettings(
                    liveFrame,
                    hasLiveValues,
                    zeroCalibration,
                    GetZeroCalibrationLiveFrame))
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
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Zero Calibration 오류", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private bool IsLiveSensorAvailable()
        {
            return IsCommunicationConnected
                && _lastLiveSensorFrame != null
                && _lastSensorFrameReceivedAt != DateTime.MinValue
                && (DateTime.Now - _lastSensorFrameReceivedAt).TotalMilliseconds <= 2000;
        }

        private SerialSensorFrame GetZeroCalibrationLiveFrame()
        {
            return IsLiveSensorAvailable() ? _lastLiveSensorFrame : null;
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
                    StopMeasurementAndEvaluate();
                    measurement.Stop();
                    _measurementResultTimer.Stop();
                    _isSimulationMode = false;
                    pictureBox1.Invalidate(measurement.Bounds);
                    pictureBox1.Invalidate(_serialStatusBounds);
                    pictureBox1.Invalidate(systemStatus.Bounds);
                    return;
                }

                GlobalSettings.SensorType = dialog.SensorType;
                _portName = dialog.PortName;
                _baudRate = dialog.BaudRate;

                UpdateSystemStatus();
                pictureBox1.Invalidate(_serialStatusBounds);
            }
        }

        private void UpdateSystemStatus()
        {
            bool isConnected = _sensorCommunication.IsConnected;
            bool isCommunicating = _sensorCommunication.IsCommunicating;
            systemStatus.UpdateStatus(isCommunicating, isCommunicating, isConnected);
            pictureBox1.Invalidate(systemStatus.Bounds);
        }

        private string GetSerialStatusText()
        {
            if (_sensorCommunication.IsSimulationMode)
            {
                return "Simulation / " + measurement.SelectedIntervalMilliseconds + " ms / Open";
            }

            if (GlobalSettings.SensorType == SensorType.Baumer)
            {
                return string.Format(
                    "Baumer / {0} / {1} bps / {2}",
                    string.IsNullOrWhiteSpace(_portName) ? "Port not set" : _portName,
                    _baudRate,
                    _sensorCommunication.IsConnected ? "Open" : "Closed");
            }

            return string.Format(
                "Simulator / {0} / {1} bps / {2}",
                string.IsNullOrWhiteSpace(_portName) ? "Port not set" : _portName,
                _baudRate,
                _sensorCommunication.IsConnected ? "Open" : "Closed");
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
            if (_saveDataBounds.Contains(location))
            {
                return PressedButtonKind.SaveData;
            }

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

            if (measurementResult.ResetButtonBounds.Contains(location))
            {
                return PressedButtonKind.ResetResult;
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
                case PressedButtonKind.Export:
                    return Properties.Resources.Export_on;
                case PressedButtonKind.ClearHistory:
                    return Properties.Resources.ClearHistory_on;
                case PressedButtonKind.SaveData:
                    return Properties.Resources.SaveData_on;
                case PressedButtonKind.ResetResult:
                    return Properties.Resources.Reset_on_Flatness;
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
                case PressedButtonKind.Export:
                    return historyLog.ExportButtonBounds;
                case PressedButtonKind.ClearHistory:
                    return historyLog.ClearButtonBounds;
                case PressedButtonKind.SaveData:
                    return _saveDataBounds;
                case PressedButtonKind.ResetResult:
                    return measurementResult.ResetButtonBounds;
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
            Stop,
            Export,
            ClearHistory,
            SaveData,
            ResetResult
        }
    }
}
