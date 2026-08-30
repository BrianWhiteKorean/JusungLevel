using System.Collections.Generic;
using System.Drawing;

namespace JusungLevel.Classes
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
                { "P1", new PointData("P1", 0.00) },
                { "P2", new PointData("P2", 0.00) },
                { "P3", new PointData("P3", 0.00) },
                { "P4", new PointData("P4", 0.00) }
            };

            ResetValueRects();
        }

        public void ResetValueRects()
        {
            ValueRects = new Dictionary<string, Rectangle>
            {
                { "P1", RectFromModule(72, 60, 138, 87) },
                { "P2", RectFromModule(206, 60, 272, 87) },
                { "P3", RectFromModule(72, 88, 138, 115) },
                { "P4", RectFromModule(206, 88, 272, 115) }
            };

            ButtonBounds = RectFromModule(17, 142, 268, 184);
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
}
