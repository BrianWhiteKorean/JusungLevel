using System.Collections.Generic;
using System.Drawing;

using JusungLevel_V2.Classes.Recording;

namespace JusungLevel_V2.Classes
{
    public class ZeroCalibrationModule
    {
        public Rectangle Bounds { get; set; }
        public Dictionary<string, PointData> Points { get; private set; }
        public Dictionary<string, Rectangle> ValueRects { get; private set; }
        public Rectangle ButtonBounds { get; private set; }
        public double P1Offset { get { return Points["P1"].Value; } }
        public double P2Offset { get { return Points["P2"].Value; } }
        public double P3Offset { get { return Points["P3"].Value; } }
        public double P4Offset { get { return Points["P4"].Value; } }
        public double P5Offset { get { return Points["P5"].Value; } }
        public double P6Offset { get { return Points["P6"].Value; } }

        public ZeroCalibrationModule(int left, int top, int right, int bottom)
        {
            Bounds = RectHelper.FromLTRB(left, top, right, bottom);

            Points = new Dictionary<string, PointData>
            {
                { "P1", new PointData("P1", 0.00) },        // Height = 24
                { "P2", new PointData("P2", 0.00) },        // Height = 24
                { "P3", new PointData("P3", 0.00) },        // Height = 24
                { "P4", new PointData("P4", 0.00) },        // Height = 24
                { "P5", new PointData("P5", 0.00) },        // Height = 24
                { "P6", new PointData("P6", 0.00) }         // Height = 24
            };

            ResetValueRects();
        }

        public void ResetValueRects()
        {
            ValueRects = new Dictionary<string, Rectangle>
            {
                { "P1", RectFromModule(55, 69, 141, 92) },
                { "P2", RectFromModule(180, 69, 273, 92) },
                { "P3", RectFromModule(55, 97, 141, 120) },
                { "P4", RectFromModule(180, 97, 273, 120) }
            };

            ButtonBounds = RectFromModule(10, 126, 246, 166);
        }

        public void SetValueRect(string name, int left, int top, int right, int bottom)
        {
            SetValueRect(name, RectHelper.FromLTRB(left, top, right, bottom));
        }

        public void SetValueRect(string name, Rectangle rect)
        {
            if (ValueRects.ContainsKey(name))
            {
                ValueRects[name] = rect;
            }
        }

        public void SetValueRects(Dictionary<string, Rectangle> valueRects)
        {
            foreach (var valueRect in valueRects)
            {
                SetValueRect(valueRect.Key, valueRect.Value);
            }
        }

        public void SetButtonBounds(Rectangle bounds)
        {
            ButtonBounds = bounds;
        }

        public void UpdateValue(string name, double newValue)
        {
            if (Points.ContainsKey(name))
            {
                Points[name].Value = newValue;
            }
        }

        public void SetOffsets(double p1, double p2, double p3, double p4)
        {
            SetOffsets(p1, p2, p3, p4, P5Offset, P6Offset);
        }

        public void SetOffsets(double p1, double p2, double p3, double p4, double p5, double p6)
        {
            UpdateValue("P1", p1);
            UpdateValue("P2", p2);
            UpdateValue("P3", p3);
            UpdateValue("P4", p4);
            UpdateValue("P5", p5);
            UpdateValue("P6", p6);
        }

        public SerialSensorFrame ApplyOffsets(SerialSensorFrame frame)
        {
            return SerialSensorFrame.Create(
                frame.P1 + P1Offset,
                frame.P2 + P2Offset,
                frame.P3 + P3Offset,
                frame.P4 + P4Offset,
                frame.P5 + P5Offset,
                frame.P6 + P6Offset);
        }

        public bool HandleClick(Point location)
        {
            return ButtonBounds.Contains(location);
        }

        public void ResetToZero()
        {
            foreach (var point in Points)
            {
                point.Value.Value = 0.00;
            }
        }

        public void Draw(Graphics graphics, Font baseFont)
        {
            graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            using (Font valueFont = new Font(baseFont.FontFamily, 14F, FontStyle.Bold))
            using (SolidBrush valueBrush = new SolidBrush(Color.FromArgb(0, 180, 255)))
            {
                foreach (string name in ValueRects.Keys)
                {
                    DrawValue(graphics, name, valueFont, valueBrush);
                }
            }
        }

        private Rectangle RectFromModule(int left, int top, int right, int bottom)
        {
            return RectHelper.FromLTRB(Bounds.Left + left, Bounds.Top + top, Bounds.Left + right, Bounds.Top + bottom);
        }

        private void DrawValue(Graphics graphics, string name, Font font, Brush brush)
        {
            using (StringFormat format = new StringFormat())
            {
                format.Alignment = StringAlignment.Near;
                format.LineAlignment = StringAlignment.Center;
                format.Trimming = StringTrimming.EllipsisCharacter;

                graphics.DrawString(Points[name].Value.ToString("0.000"), font, brush, ValueRects[name], format);
            }
        }
    }
    public static class SharedZeroCalibration
    {
        private static double _p1Offset;
        private static double _p2Offset;
        private static double _p3Offset;
        private static double _p4Offset;
        private static double _p5Offset;
        private static double _p6Offset;

        public static void ApplyTo(ZeroCalibrationModule calibration)
        {
            if (calibration == null)
            {
                return;
            }

            calibration.SetOffsets(_p1Offset, _p2Offset, _p3Offset, _p4Offset, _p5Offset, _p6Offset);
        }

        public static void UpdateFrom(ZeroCalibrationModule calibration)
        {
            if (calibration == null)
            {
                return;
            }

            _p1Offset = calibration.P1Offset;
            _p2Offset = calibration.P2Offset;
            _p3Offset = calibration.P3Offset;
            _p4Offset = calibration.P4Offset;
            _p5Offset = calibration.P5Offset;
            _p6Offset = calibration.P6Offset;
        }
    }
}




