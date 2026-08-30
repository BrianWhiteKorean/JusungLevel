using JusungLevel.Classes;
using System;
using System.Drawing;
using System.IO.Ports;
using System.Text;
using System.Windows.Forms;

namespace JusungLevel
{
    public partial class FormMain : Form
    {
        private readonly DisplayRect _displayRect = new DisplayRect();
        private readonly Timer _clockTimer;
        private readonly Timer _measurementSampleTimer;
        private readonly Timer _simulationTimer;
        private readonly SerialPort _serialPort = new SerialPort();
        private readonly StringBuilder _rxBuffer = new StringBuilder();
        private const float SystemTimeFontSize = 12F;
        private const double SimulationStep = 0.1;

        private string _portName = "COM1";
        private int _baudRate = 9600;
        private bool _isSimulationMode;
        private Rectangle _simulationToggleBounds;
        private Rectangle _serialSettingsBounds;
        private Rectangle _serialStatusBounds;
        private bool _isClosing;
        private DateTime _lastMeasurementSampleAt = DateTime.MinValue;
        private DateTime _lastSensorFrameReceivedAt = DateTime.MinValue;
        private SerialSensorFrame _lastLiveSensorFrame;
        private double _simulationP1;
        private double _simulationP2;
        private double _simulationP3;
        private double _simulationP4;
        private int _simulationP1Direction = 1;
        private int _simulationP2Direction = 1;
        private int _simulationP3Direction = 1;
        private int _simulationP4Direction = 1;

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

        public FormMain()
        {
            InitializeComponent();

            pictureBox1.Paint += pictureBox1_Paint;
            pictureBox1.MouseClick += pictureBox1_MouseClick;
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

            InitRect();
        }

        private void FormMain_Load(object sender, EventArgs e)
        {
            //Size = new Size(1536+10, 1024+40);
        }

        public void InitRect()
        {
            zeroCalibration = new ZeroCalibrationModule(12, 58, 295, 245);
            targetReference = new TargetReference(570, 58, 819, 237);
            levelingResult = new LevelingResult(831, 58, 1523, 237);
            sensorReadings = new SensorReadings(12, 253, 426, 501);
            tiltView = new TiltView(437, 245, 1018, 501);
            heightMap = new HeightMap(1028, 245, 1524, 501);
            adjustInstructions = new AdjustInstructions(12, 507, 1018, 829);
            historyLog = new HistoryLog(12, 837, 1018, 963);
            systemStatus = new SystemStatus(1028, 724, 1524, 846);
            measurement = new Measurement(307, 58, 562, 237);
            _simulationToggleBounds = RectHelper.FromLTRB(12, 10, 64, 58);
            _serialStatusBounds = RectHelper.FromLTRB(1250, 13, 1460, 45);
            _serialSettingsBounds = RectHelper.FromLTRB(1456, 10, 1510, 55);
        }

        private void clockTimer_Tick(object sender, EventArgs e)
        {
            pictureBox1.Invalidate(_displayRect.SystemTime);
            pictureBox1.Invalidate(_serialStatusBounds);
            UpdateSystemStatus();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _isClosing = true;
            _clockTimer.Stop();
            _clockTimer.Dispose();
            _measurementSampleTimer.Stop();
            _measurementSampleTimer.Dispose();
            _simulationTimer.Stop();
            _simulationTimer.Dispose();
            _serialPort.DataReceived -= serialPort_DataReceived;
            CloseSerialPort();
            _serialPort.Dispose();

            base.OnFormClosed(e);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            _isClosing = true;
            _measurementSampleTimer.Stop();
            _simulationTimer.Stop();
            _serialPort.DataReceived -= serialPort_DataReceived;
            CloseSerialPort();

            base.OnFormClosing(e);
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
            DrawText(e.Graphics, _displayRect.SystemTime, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"), Color.White, SystemTimeFontSize);
            DrawSerialStatus(e.Graphics);
        }

        private void pictureBox1_MouseClick(object sender, MouseEventArgs e)
        {
            if (_simulationToggleBounds.Contains(e.Location))
            {
                ToggleSimulationMode();
                return;
            }

            if (_serialSettingsBounds.Contains(e.Location))
            {
                ShowSerialSettings();
                pictureBox1.Invalidate(_serialStatusBounds);
                return;
            }

            if (zeroCalibration.HandleClick(e.Location))
            {
                ShowZeroCalibrationSettings();
                return;
            }

            bool wasReceiving = measurement.IsReceiving;

            if (measurement.HandleClick(e.Location))
            {
                if (!wasReceiving && measurement.IsReceiving)
                {
                    _rxBuffer.Clear();
                    _lastMeasurementSampleAt = DateTime.MinValue;
                    _lastSensorFrameReceivedAt = DateTime.MinValue;
                    levelingResult.ResetMeasurementData(true);
                    if (_isSimulationMode || TryOpenSerialPort())
                    {
                        _measurementSampleTimer.Start();
                    }
                    else
                    {
                        measurement.Stop();
                    }
                }
                else if (wasReceiving && !measurement.IsReceiving)
                {
                    _measurementSampleTimer.Stop();
                    _lastMeasurementSampleAt = DateTime.MinValue;
                    levelingResult.ResetMeasurementData(false);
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

        private void serialPort_DataReceived(object sender, SerialDataReceivedEventArgs e)
        {
            if (_isClosing || !_serialPort.IsOpen)
            {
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
            UpdateSystemStatus();
        }

        private void TryCaptureMeasurementSample(SerialSensorFrame frame)
        {
            if (!measurement.IsReceiving)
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

            ApplyLevelingResult();
        }

        private void ApplyLevelingResult()
        {
            tiltView.UpdateValue("TiltX", levelingResult.TiltX);
            tiltView.UpdateValue("TiltY", levelingResult.TiltY);

            adjustInstructions.UpdateValue("P1", levelingResult.LastAverageP1);
            adjustInstructions.UpdateValue("P2", levelingResult.LastAverageP2);
            adjustInstructions.UpdateValue("P3", levelingResult.LastAverageP3);
            adjustInstructions.UpdateValue("P4", levelingResult.LastAverageP4);
            adjustInstructions.UpdateValue("AVG", levelingResult.HeightAvg);

            historyLog.Add(levelingResult, "-");

            pictureBox1.Invalidate(levelingResult.Bounds);
            pictureBox1.Invalidate(tiltView.Bounds);
            pictureBox1.Invalidate(adjustInstructions.Bounds);
            pictureBox1.Invalidate(historyLog.Bounds);
        }

        private void ToggleSimulationMode()
        {
            _isSimulationMode = !_isSimulationMode;

            if (_isSimulationMode)
            {
                Text = "LevelingControl [Simulation]";
                _lastSensorFrameReceivedAt = DateTime.MinValue;
                ResetSimulationValues();
                _simulationTimer.Start();
                simulationTimer_Tick(this, EventArgs.Empty);
            }
            else
            {
                Text = "LevelingControl";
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
            ApplySensorFrame(SerialSensorFrame.Create(
                _simulationP1,
                _simulationP2,
                _simulationP3,
                _simulationP4));

            _simulationP1 = MoveSimulationValue(_simulationP1, 4.5, 5.3, ref _simulationP1Direction);
            _simulationP2 = MoveSimulationValue(_simulationP2, 5.0, 5.3, ref _simulationP2Direction);
            _simulationP3 = MoveSimulationValue(_simulationP3, 4.8, 5.5, ref _simulationP3Direction);
            _simulationP4 = MoveSimulationValue(_simulationP4, 4.4, 5.5, ref _simulationP4Direction);
        }

        private void ResetSimulationValues()
        {
            _simulationP1 = 4.5;
            _simulationP2 = 5.0;
            _simulationP3 = 4.8;
            _simulationP4 = 4.4;
            _simulationP1Direction = 1;
            _simulationP2Direction = 1;
            _simulationP3Direction = 1;
            _simulationP4Direction = 1;
        }

        private double MoveSimulationValue(double currentValue, double minValue, double maxValue, ref int direction)
        {
            double nextValue = currentValue + (SimulationStep * direction);

            if (nextValue >= maxValue)
            {
                direction = -1;
                return maxValue;
            }

            if (nextValue <= minValue)
            {
                direction = 1;
                return minValue;
            }

            return Math.Round(nextValue, 1);
        }

        private void ShowZeroCalibrationSettings()
        {
            bool hasLiveValues = IsLiveSensorAvailable();
            SerialSensorFrame liveFrame = hasLiveValues
                ? _lastLiveSensorFrame
                : SerialSensorFrame.Create(0.0, 0.0, 0.0, 0.0);

            using (var dialog = new FormZeroCalibrationSettings(liveFrame, hasLiveValues, zeroCalibration))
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
            }

            pictureBox1.Invalidate(zeroCalibration.Bounds);

            if (hasLiveValues)
            {
                ApplyCalibratedDisplay(zeroCalibration.ApplyOffsets(_lastLiveSensorFrame));
            }
        }

        private bool IsLiveSensorAvailable()
        {
            return (_serialPort.IsOpen || _isSimulationMode)
                && _lastLiveSensorFrame != null
                && _lastSensorFrameReceivedAt != DateTime.MinValue
                && (DateTime.Now - _lastSensorFrameReceivedAt).TotalMilliseconds <= 2000;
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
                    measurement.Stop();
                    _measurementSampleTimer.Stop();
                    _lastMeasurementSampleAt = DateTime.MinValue;
                    _lastSensorFrameReceivedAt = DateTime.MinValue;
                    UpdateSystemStatus();
                    pictureBox1.Invalidate(measurement.Bounds);
                    pictureBox1.Invalidate(_serialStatusBounds);
                    return;
                }

                _portName = dialog.PortName;
                _baudRate = dialog.BaudRate;
            }

            TryOpenSerialPort();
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
        }

        private void UpdateSystemStatus()
        {
            bool isCommunicating = (_serialPort.IsOpen || _isSimulationMode)
                && _lastSensorFrameReceivedAt != DateTime.MinValue
                && (DateTime.Now - _lastSensorFrameReceivedAt).TotalMilliseconds <= 2000;

            systemStatus.UpdateStatus(isCommunicating, isCommunicating);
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

                _lastSensorFrameReceivedAt = DateTime.MinValue;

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

            return string.Format(
                "{0} / {1} bps / {2}",
                string.IsNullOrWhiteSpace(_portName) ? "Port not set" : _portName,
                _baudRate,
                _serialPort.IsOpen ? "Open" : "Closed");
        }

        private void DrawSerialStatus(Graphics graphics)
        {
            using (Brush backgroundBrush = new SolidBrush(Color.Black))
            using (Brush textBrush = new SolidBrush(Color.FromArgb(0, 180, 255)))
            using (Font font = new Font(Font.FontFamily, 9F, FontStyle.Bold))
            using (StringFormat format = new StringFormat())
            {
                format.Alignment = StringAlignment.Center;
                format.LineAlignment = StringAlignment.Center;
                format.Trimming = StringTrimming.EllipsisCharacter;

                graphics.FillRectangle(backgroundBrush, Rectangle.Inflate(_serialStatusBounds, -3, -3));
                graphics.DrawString(GetSerialStatusText(), font, textBrush, _serialStatusBounds, format);
            }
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
    }
}
