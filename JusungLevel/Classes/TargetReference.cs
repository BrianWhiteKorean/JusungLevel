using System.Collections.Generic;
using System.Drawing;

namespace JusungLevel.Classes
{
    // ��ǥ�� /���ذ� ���� Ŭ����
    public class TargetReference
    {
        private const double HeightTolerance = 0.20;

        public Rectangle Bounds { get; set; }
        public Dictionary<string, PointData> Points { get; private set; }
        public Dictionary<string, Rectangle> ValueRects { get; private set; }

        public double TargetHeight
        {
            get { return Points["TargetHeight"].Value; }
        }

        public double Tolerance
        {
            get { return HeightTolerance; }
        }

        public TargetReference(int left, int top, int right, int bottom)
        {
            Bounds = RectHelper.FromLTRB(left, top, right, bottom);

            Points = new Dictionary<string, PointData>
            {
                { "TargetHeight", new PointData("TargetHeight", 5.00) }
            };

            ResetValueRects();
        }

        public void ResetValueRects()
        {
            ValueRects = new Dictionary<string, Rectangle>
            {
                { "TargetHeight", RectFromModule(224, 74, 286, 106) },
                { "Tolerance", RectFromModule(185, 156, 286, 184) }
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

        public bool IsTargetHeightValue(Point location)
        {
            return ValueRects["TargetHeight"].Contains(location);
        }

        public void Draw(Graphics graphics, Font baseFont)
        {
            graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            using (SolidBrush valueBrush = new SolidBrush(Color.FromArgb(205, 88, 255)))
            using (Font targetFont = new Font(baseFont.FontFamily, 26F, FontStyle.Bold))
            using (Font toleranceFont = new Font(baseFont.FontFamily, 14F, FontStyle.Bold))
            {
                DrawValue(graphics, "TargetHeight", TargetHeight.ToString("0.00"), targetFont, valueBrush);
                DrawValue(graphics, "Tolerance", GetToleranceRangeText(), toleranceFont, valueBrush);
            }
        }

        private string GetToleranceRangeText()
        {
            return string.Format("{0:0.0}~{1:0.0}", TargetHeight - Tolerance, TargetHeight + Tolerance);
        }

        private Rectangle RectFromModule(int left, int top, int right, int bottom)
        {
            return RectHelper.FromLTRB(Bounds.Left + left, Bounds.Top + top, Bounds.Left + right, Bounds.Top + bottom);
        }

        private void DrawValue(Graphics graphics, string name, string text, Font font, Brush brush)
        {
            using (StringFormat format = new StringFormat())
            {
                format.Alignment = StringAlignment.Near;
                format.LineAlignment = StringAlignment.Center;
                format.Trimming = StringTrimming.EllipsisCharacter;

                using (SolidBrush backgroundBrush = new SolidBrush(Color.FromArgb(15, 24, 39)))
                {
                    graphics.FillRectangle(backgroundBrush, ValueRects[name]);
                }

                graphics.DrawString(text, font, brush, ValueRects[name], format);
            }
        }
    }
}
