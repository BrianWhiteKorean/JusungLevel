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

        public ZeroCalibrationModule(int left, int top, int right, int bottom)
        {
            Bounds = RectHelper.FromLTRB(left, top, right, bottom);

            Points = new Dictionary<string, PointData>
            {
                { "P1", new PointData("P1", 0.00) },        // Height = 24
                { "P2", new PointData("P2", 0.00) },        // Height = 24
                { "P3", new PointData("P3", 0.00) },        // Height = 24
                { "P4", new PointData("P4", 0.00) }         // Height = 24
            };

            ResetValueRects();
        }

        public void ResetValueRects()
        {
            ValueRects = new Dictionary<string, Rectangle>
            {
                { "P1", RectFromModule(65, 68, 141, 92) },
                { "P2", RectFromModule(190, 68, 273, 92) },
                { "P3", RectFromModule(65, 96, 141, 120) },
                { "P4", RectFromModule(190, 96, 273, 120) }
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
            UpdateValue("P1", p1);
            UpdateValue("P2", p2);
            UpdateValue("P3", p3);
            UpdateValue("P4", p4);
        }

        public SerialSensorFrame ApplyOffsets(SerialSensorFrame frame)
        {
            return SerialSensorFrame.Create(
                frame.P1 + P1Offset,
                frame.P2 + P2Offset,
                frame.P3 + P3Offset,
                frame.P4 + P4Offset);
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
                DrawValue(graphics, "P1", valueFont, valueBrush);
                DrawValue(graphics, "P2", valueFont, valueBrush);
                DrawValue(graphics, "P3", valueFont, valueBrush);
                DrawValue(graphics, "P4", valueFont, valueBrush);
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

                graphics.DrawString(Points[name].Value.ToString("0.00"), font, brush, ValueRects[name], format);
            }
        }
    }
    public static class SharedZeroCalibration
    {
        private static double _p1Offset;
        private static double _p2Offset;
        private static double _p3Offset;
        private static double _p4Offset;

        public static void ApplyTo(ZeroCalibrationModule calibration)
        {
            if (calibration == null)
            {
                return;
            }

            calibration.SetOffsets(_p1Offset, _p2Offset, _p3Offset, _p4Offset);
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
        }
    }
}




