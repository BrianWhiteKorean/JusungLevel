using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace JusungLevel_V2.Classes.Recording
{
    public class SerialSensorFrame
    {
        public double P1 { get; private set; }
        public double P2 { get; private set; }
        public double P3 { get; private set; }
        public double P4 { get; private set; }
        public double P5 { get; private set; }
        public double P6 { get; private set; }

        private SerialSensorFrame(double p1, double p2, double p3, double p4, double p5, double p6)
        {
            P1 = p1;
            P2 = p2;
            P3 = p3;
            P4 = p4;
            P5 = p5;
            P6 = p6;
        }

        public static SerialSensorFrame Create(double p1, double p2, double p3, double p4)
        {
            return new SerialSensorFrame(p1, p2, p3, p4, double.NaN, double.NaN);
        }

        public static SerialSensorFrame Create(double p1, double p2, double p3, double p4, double p5, double p6)
        {
            return new SerialSensorFrame(p1, p2, p3, p4, p5, p6);
        }

        public double GetValue(int sensorNumber)
        {
            switch (sensorNumber)
            {
                case 1:
                    return P1;
                case 2:
                    return P2;
                case 3:
                    return P3;
                case 4:
                    return P4;
                case 5:
                    return P5;
                case 6:
                    return P6;
                default:
                    return double.NaN;
            }
        }

        public static bool TryParse(string frame, out SerialSensorFrame sensorFrame)
        {
            sensorFrame = null;

            if (string.IsNullOrWhiteSpace(frame))
            {
                return false;
            }

            frame = frame.Trim();

            if (!frame.StartsWith("$") || !frame.Contains("*"))
            {
                return false;
            }

            int checksumIndex = frame.LastIndexOf('*');
            string payload = frame.Substring(1, checksumIndex - 1);
            string checksumText = frame.Substring(checksumIndex + 1).Trim();

            if (!string.Equals(CalculateChecksum(payload), checksumText, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            Dictionary<string, double> values = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);

            foreach (string part in payload.Split(','))
            {
                string[] parts = part.Split('=');

                if (parts.Length != 2)
                {
                    return false;
                }

                if (!double.TryParse(parts[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double value))
                {
                    return false;
                }

                values[parts[0].Trim()] = value;
            }

            if (!values.ContainsKey("P1") || !values.ContainsKey("P2") || !values.ContainsKey("P3") || !values.ContainsKey("P4"))
            {
                return false;
            }

            sensorFrame = new SerialSensorFrame(
                values["P1"],
                values["P2"],
                values["P3"],
                values["P4"],
                values.ContainsKey("P5") ? values["P5"] : double.NaN,
                values.ContainsKey("P6") ? values["P6"] : double.NaN);
            return true;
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
    }
}




