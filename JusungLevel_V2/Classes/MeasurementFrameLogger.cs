using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;
using JusungLevel_V2.Classes.Recording;

namespace JusungLevel_V2.Classes
{
    public class MeasurementFrameLogger : IDisposable
    {
        private readonly object _syncRoot = new object();
        private StreamWriter _writer;

        public string CurrentFilePath { get; private set; }

        public bool IsOpen
        {
            get { return _writer != null; }
        }

        public void Start(string sourceName)
        {
            lock (_syncRoot)
            {
                Stop();

                string logDirectory = Path.Combine(Application.StartupPath, "MeasurementLogs");
                Directory.CreateDirectory(logDirectory);

                string fileName = string.Format(
                    CultureInfo.InvariantCulture,
                    "{0}_{1}.log",
                    string.IsNullOrWhiteSpace(sourceName) ? "Measurement" : sourceName,
                    DateTime.Now.ToString("yyyyMMdd_HHmmss_fff", CultureInfo.InvariantCulture));

                CurrentFilePath = Path.Combine(logDirectory, fileName);
                _writer = new StreamWriter(CurrentFilePath, false, new UTF8Encoding(false));
                _writer.AutoFlush = true;
            }
        }

        public void WriteFrame(SerialSensorFrame frame)
        {
            if (frame == null)
            {
                return;
            }

            lock (_syncRoot)
            {
                if (_writer == null)
                {
                    return;
                }

                try
                {
                    _writer.WriteLine(FormatFrame(DateTime.Now, frame));
                }
                catch (IOException)
                {
                    Stop();
                }
                catch (ObjectDisposedException)
                {
                    _writer = null;
                    CurrentFilePath = null;
                }
            }
        }

        public void Stop()
        {
            lock (_syncRoot)
            {
                if (_writer != null)
                {
                    _writer.Dispose();
                    _writer = null;
                }
            }
        }

        public void Dispose()
        {
            Stop();
        }

        private static string FormatFrame(DateTime measuredAt, SerialSensorFrame frame)
        {
            StringBuilder builder = new StringBuilder();
            builder.Append(measuredAt.ToString("HH:mm:ss:fff", CultureInfo.InvariantCulture));
            builder.Append(",");

            for (int i = 1; i <= 6; i++)
            {
                builder.Append('\t');
                builder.Append("P");
                builder.Append(i.ToString(CultureInfo.InvariantCulture));
                builder.Append(":");
                builder.Append(FormatValue(frame.GetValue(i)));
            }

            return builder.ToString();
        }

        private static string FormatValue(double value)
        {
            return double.IsNaN(value) || double.IsInfinity(value)
                ? "NaN"
                : value.ToString("0.000", CultureInfo.InvariantCulture);
        }
    }
}
