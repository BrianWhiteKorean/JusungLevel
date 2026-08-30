using System.Collections.Generic;
using System.Drawing;

namespace JusungLevel.Classes
{
    public class TiltView
    {
        public Rectangle Bounds { get; set; }
        public Dictionary<string, PointData> Points { get; private set; }
        public Dictionary<string, Rectangle> ValueRects { get; private set; }

        public TiltView(int left, int top, int right, int bottom)
        {
            Bounds = RectHelper.FromLTRB(left, top, right, bottom);

            Points = new Dictionary<string, PointData>
            {
                { "TiltX", new PointData("TiltX", -0.05) },
                { "TiltY", new PointData("TiltY", 0.03) }
            };

            ResetValueRects();
        }

        public void ResetValueRects()
        {
            ValueRects = new Dictionary<string, Rectangle>
            {
                { "TiltX", RectFromModule(135, 71, 229, 96) },
                { "TiltY", RectFromModule(524, 71, 608, 96) }
            };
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

        public void Draw(Graphics graphics, Font baseFont)
        {
            graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            using (Font valueFont = new Font(baseFont.FontFamily, 14F, FontStyle.Bold))
            using (SolidBrush valueBrush = new SolidBrush(Color.FromArgb(95, 215, 35)))
            {
                DrawValue(graphics, "TiltX", valueFont, valueBrush);
                DrawValue(graphics, "TiltY", valueFont, valueBrush);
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
                format.Alignment = StringAlignment.Center;
                format.LineAlignment = StringAlignment.Center;
                format.Trimming = StringTrimming.EllipsisCharacter;

                using (SolidBrush backgroundBrush = new SolidBrush(Color.FromArgb(14, 24, 42)))
                {
                    graphics.FillRectangle(backgroundBrush, ValueRects[name]);
                }

                graphics.DrawString(Points[name].Value.ToString("0.00"), font, brush, ValueRects[name], format);
            }
        }
    }
}
