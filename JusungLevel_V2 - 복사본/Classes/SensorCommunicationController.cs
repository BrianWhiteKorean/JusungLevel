using System;
using System.IO.Ports;
using System.Text;
using System.Windows.Forms;
using JusungLevel_V2.Classes.Recording;

namespace JusungLevel_V2.Classes
{
    public class SensorFrameReceivedEventArgs : EventArgs
    {
        public SensorFrameReceivedEventArgs(SerialSensorFrame frame)
        {
            Frame = frame;
        }

        public SerialSensorFrame Frame { get; private set; }
    }

    public class SensorCommunicationController : IDisposable
    {
        private readonly Control _invokeControl;
        private readonly SystemStatusOwner _owner;
        private readonly SerialPort _serialPort = new SerialPort();
        private readonly StringBuilder _rxBuffer = new StringBuilder();
        private readonly Timer _pollTimer = new Timer();
        private readonly Timer _simulationTimer = new Timer();
        private readonly Random _simulationRandom = new Random();
        private BaumerModbusRtuPoller _baumerPoller = new BaumerModbusRtuPoller();
        private SerialSensorFrame _lastLiveFrame;
        private DateTime _simulationStartedAt = DateTime.MinValue;
        private bool _isClosing;
        private int _sensorCount = 4;

        public event EventHandler<SensorFrameReceivedEventArgs> FrameReceived;

        public SensorCommunicationController(Control invokeControl, SystemStatusOwner owner)
        {
            _invokeControl = invokeControl;
            _owner = owner;
            PortName = "COM1";
            BaudRate = 9600;
            LastFrameReceivedAt = DateTime.MinValue;

            _serialPort.DataReceived += serialPort_DataReceived;
            _pollTimer.Tick += pollTimer_Tick;
            _simulationTimer.Tick += simulationTimer_Tick;
        }

        public string PortName { get; private set; }
        public int BaudRate { get; private set; }
        public bool IsSimulationMode { get; private set; }
        public DateTime LastFrameReceivedAt { get; private set; }

        public bool IsConnected
        {
            get { return _serialPort.IsOpen || IsSimulationMode; }
        }

        public bool IsCommunicating
        {
            get
            {
                return IsConnected
                    && LastFrameReceivedAt != DateTime.MinValue
                    && (DateTime.Now - LastFrameReceivedAt).TotalMilliseconds <= 2000;
            }
        }

        public void Configure(string portName, int baudRate)
        {
            PortName = portName;
            BaudRate = baudRate;
        }

        public void Start(int sensorCount, int perSensorIntervalMilliseconds)
        {
            if (SystemStatus.IsCommunicationOwnedByOther(_owner))
            {
                string other = _owner == SystemStatusOwner.Recording ? "Flatness" : "Recording";
                throw new InvalidOperationException(other + " 화면에서 통신이 연결되어 있습니다.\r\n통신 연결을 종료한 후 다시 시도하세요.");
            }

            _sensorCount = Math.Max(1, Math.Min(6, sensorCount));
            LastFrameReceivedAt = DateTime.MinValue;
            _lastLiveFrame = CreateEmptyFrame();
            _rxBuffer.Clear();
            _baumerPoller = new BaumerModbusRtuPoller(CreateSlaveIds(_sensorCount));
            _baumerPoller.Reset();
            SystemStatus.AcquireCommunication(_owner);

            if (GlobalSettings.SensorType == SensorType.Simulator)
            {
                IsSimulationMode = true;
                ResetSimulationValues();
                _simulationTimer.Interval = Math.Max(50, perSensorIntervalMilliseconds);
                _simulationTimer.Start();
                simulationTimer_Tick(this, EventArgs.Empty);
                return;
            }

            IsSimulationMode = false;
            EnsureSerialPortOpen();
            _pollTimer.Interval = Math.Max(10, perSensorIntervalMilliseconds / _sensorCount);
            _pollTimer.Start();
            SendBaumerPollRequest();
        }

        public void Stop()
        {
            _pollTimer.Stop();
            _simulationTimer.Stop();
            CloseSerialPort();
            IsSimulationMode = false;
            SystemStatus.ReleaseCommunication(_owner);
        }

        public void Dispose()
        {
            _isClosing = true;
            _pollTimer.Stop();
            _pollTimer.Dispose();
            _simulationTimer.Stop();
            _simulationTimer.Dispose();
            _serialPort.DataReceived -= serialPort_DataReceived;
            Stop();
            _serialPort.Dispose();
        }

        private void EnsureSerialPortOpen()
        {
            if (string.IsNullOrWhiteSpace(PortName))
            {
                throw new InvalidOperationException("통신포트를 설정하세요.");
            }

            if (_serialPort.IsOpen)
            {
                return;
            }

            _serialPort.PortName = PortName;
            _serialPort.BaudRate = BaudRate;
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
            }
            catch (ObjectDisposedException)
            {
            }
            catch (InvalidOperationException)
            {
            }
        }

        private void pollTimer_Tick(object sender, EventArgs e)
        {
            SendBaumerPollRequest();
        }

        private void SendBaumerPollRequest()
        {
            if (_isClosing || IsSimulationMode || GlobalSettings.SensorType != SensorType.Baumer || !_serialPort.IsOpen)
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

        private void serialPort_DataReceived(object sender, SerialDataReceivedEventArgs e)
        {
            if (_isClosing || !_serialPort.IsOpen)
            {
                return;
            }

            if (GlobalSettings.SensorType == SensorType.Baumer)
            {
                ProcessBaumerReceivedBytes(ReadBytes());
                return;
            }

            ProcessReceivedText(ReadText());
        }

        private byte[] ReadBytes()
        {
            try
            {
                int length = _serialPort.BytesToRead;
                byte[] receivedBytes = new byte[length];
                int read = _serialPort.Read(receivedBytes, 0, receivedBytes.Length);

                if (read != receivedBytes.Length)
                {
                    Array.Resize(ref receivedBytes, read);
                }

                return receivedBytes;
            }
            catch (ObjectDisposedException)
            {
                return new byte[0];
            }
            catch (InvalidOperationException)
            {
                return new byte[0];
            }
        }

        private string ReadText()
        {
            try
            {
                return _serialPort.ReadExisting();
            }
            catch (ObjectDisposedException)
            {
                return string.Empty;
            }
            catch (InvalidOperationException)
            {
                return string.Empty;
            }
        }

        private void ProcessBaumerReceivedBytes(byte[] receivedBytes)
        {
            if (receivedBytes == null || receivedBytes.Length == 0)
            {
                return;
            }

            PostToUi(() =>
            {
                if (_baumerPoller.AppendReceivedBytes(receivedBytes, out int channelIndex, out double distance, out SerialSensorFrame frame))
                {
                    ApplyBaumerReading(channelIndex, distance);
                }
            });
        }

        private void ApplyBaumerReading(int channelIndex, double distance)
        {
            if (channelIndex < 0)
            {
                return;
            }

            double[] values = GetFrameValues(_lastLiveFrame);
            if (channelIndex < values.Length)
            {
                values[channelIndex] = distance;
            }

            RaiseFrameReceived(SerialSensorFrame.Create(values[0], values[1], values[2], values[3], values[4], values[5]));
        }

        private void ProcessReceivedText(string receivedText)
        {
            if (string.IsNullOrEmpty(receivedText))
            {
                return;
            }

            PostToUi(() =>
            {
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

                    if (SerialSensorFrame.TryParse(frameText, out SerialSensorFrame frame))
                    {
                        RaiseFrameReceived(frame);
                    }
                }
            });
        }

        private void simulationTimer_Tick(object sender, EventArgs e)
        {
            RaiseFrameReceived(CreateSimulationFrame());
        }

        private void RaiseFrameReceived(SerialSensorFrame frame)
        {
            _lastLiveFrame = frame;
            LastFrameReceivedAt = DateTime.Now;

            EventHandler<SensorFrameReceivedEventArgs> handler = FrameReceived;
            if (handler != null)
            {
                handler(this, new SensorFrameReceivedEventArgs(frame));
            }
        }

        private void PostToUi(Action action)
        {
            if (_invokeControl == null || _invokeControl.IsDisposed || !_invokeControl.IsHandleCreated)
            {
                return;
            }

            try
            {
                _invokeControl.BeginInvoke(action);
            }
            catch (ObjectDisposedException)
            {
            }
            catch (InvalidOperationException)
            {
            }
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

            double phase = (DateTime.Now - _simulationStartedAt).TotalSeconds;
            double[] values = new double[6];

            for (int i = 0; i < values.Length; i++)
            {
                if (i >= _sensorCount)
                {
                    values[i] = double.NaN;
                    continue;
                }

                double wave = Math.Sin((phase * Math.PI * 0.7) + i) * 0.08;
                values[i] = Math.Round(5.0 + wave + NextSimulationJitter(0.015), 3);
            }

            return SerialSensorFrame.Create(values[0], values[1], values[2], values[3], values[4], values[5]);
        }

        private double NextSimulationJitter(double range)
        {
            return (_simulationRandom.NextDouble() * 2.0 - 1.0) * range;
        }

        private SerialSensorFrame CreateEmptyFrame()
        {
            return SerialSensorFrame.Create(double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN);
        }

        private static byte[] CreateSlaveIds(int sensorCount)
        {
            byte[] slaveIds = new byte[sensorCount];

            for (int i = 0; i < sensorCount; i++)
            {
                slaveIds[i] = (byte)(i + 1);
            }

            return slaveIds;
        }

        private static double[] GetFrameValues(SerialSensorFrame frame)
        {
            if (frame == null)
            {
                return new[] { double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN };
            }

            return new[] { frame.P1, frame.P2, frame.P3, frame.P4, frame.P5, frame.P6 };
        }
    }
}
