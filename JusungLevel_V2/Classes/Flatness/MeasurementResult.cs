using System.Collections.Generic;
using System.Drawing;

namespace JusungLevel_V2.Classes.Flatness
{
    public class MeasurementResult
    {
        public Rectangle Bounds { get; private set; }
        public Rectangle ResetButtonBounds { get; private set; }
        public Dictionary<string, Rectangle> ValueRects { get; private set; }
        public double Average { get; private set; }
        public double MainDiskFlatness { get; private set; }
        public double HorizontalVerticalMin { get; private set; }
        public double HorizontalVerticalMax { get; private set; }
        public double HorizontalVerticalFlatness { get; private set; }
        public string Result { get; private set; }
        public bool HasAverage { get; private set; }
        public bool HasResult { get; private set; }

        public MeasurementResult(int left, int top, int right, int bottom)
        {
            Bounds = RectHelper.FromLTRB(left, top, right, bottom);
            ResetValueRects();
            Clear();
        }

        public void ResetValueRects()
        {
            ValueRects = new Dictionary<string, Rectangle>
            {
                { "Average", RectFromModule(20, 116, 150, 166) },
                { "MainDiskFlatness", RectFromModule(225, 116, 355, 166) },
                { "HorizontalVerticalMin", RectFromModule(455, 116, 585, 166) },
                { "HorizontalVerticalMax", RectFromModule(665, 116, 795, 166) },
                { "HorizontalVerticalFlatness", RectFromModule(875, 116, 1005, 166) },
                { "Result", RectFromModule(1070, 111, 1240, 169) }
            };

            ResetButtonBounds = RectFromModule(82, 8, 154, 29);
        }

        public void UpdateValues(double average, double mainDiskFlatness, double horizontalVerticalMin, double horizontalVerticalMax, double horizontalVerticalFlatness, string result)
        {
            Average = average;
            MainDiskFlatness = mainDiskFlatness;
            HorizontalVerticalMin = horizontalVerticalMin;
            HorizontalVerticalMax = horizontalVerticalMax;
            HorizontalVerticalFlatness = horizontalVerticalFlatness;
            Result = result == "OK" ? "OK" : "REJECT";
            HasAverage = true;
            HasResult = true;
        }

        public void UpdateAverage(double average)
        {
            Average = average;
            HasAverage = true;
        }

        public void Clear()
        {
            Average = 0.0;
            MainDiskFlatness = 0.0;
            HorizontalVerticalMin = 0.0;
            HorizontalVerticalMax = 0.0;
            HorizontalVerticalFlatness = 0.0;
            Result = string.Empty;
            HasAverage = false;
            HasResult = false;
        }

        public bool HandleClick(Point location)
        {
            if (!ResetButtonBounds.Contains(location))
            {
                return false;
            }

            Clear();
            return true;
        }

        public bool IsClickable(Point location)
        {
            return ResetButtonBounds.Contains(location);
        }

        public void Draw(Graphics graphics)
        {
            graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            using (Brush valueBrush = new SolidBrush(Color.FromArgb(26, 196, 148)))
            using (Brush rejectBrush = new SolidBrush(Color.FromArgb(255, 75, 30)))
            using (Brush okBrush = new SolidBrush(Color.FromArgb(26, 196, 148)))
            using (Font valueFont = CreateFont(26F, FontStyle.Bold))
            using (Font resultFont = CreateFont(26F, FontStyle.Bold))
            {
                if (!HasAverage)
                {
                    return;
                }

                DrawValue(graphics, "Average", Average, valueFont, valueBrush);

                if (HasResult)
                {
                    DrawValue(graphics, "MainDiskFlatness", MainDiskFlatness, valueFont, valueBrush);
                    DrawValue(graphics, "HorizontalVerticalMin", HorizontalVerticalMin, valueFont, valueBrush);
                    DrawValue(graphics, "HorizontalVerticalMax", HorizontalVerticalMax, valueFont, valueBrush);
                    DrawValue(graphics, "HorizontalVerticalFlatness", HorizontalVerticalFlatness, valueFont, valueBrush);
                    DrawText(graphics, ValueRects["Result"], Result, resultFont, Result == "OK" ? okBrush : rejectBrush, StringAlignment.Center);
                }
            }
        }

        private Font CreateFont(float size, FontStyle style)
        {
            return new Font("Pretandard", size, style, GraphicsUnit.Point, 129);
        }

        private void DrawValue(Graphics graphics, string name, double value, Font font, Brush brush)
        {
            DrawText(graphics, ValueRects[name], value.ToString("0.00"), font, brush, StringAlignment.Far);
        }

        private void DrawText(Graphics graphics, Rectangle rect, string text, Font font, Brush brush, StringAlignment alignment)
        {
            using (StringFormat format = new StringFormat())
            {
                format.Alignment = alignment;
                format.LineAlignment = StringAlignment.Center;
                format.Trimming = StringTrimming.EllipsisCharacter;
                format.FormatFlags = StringFormatFlags.NoWrap;

                graphics.DrawString(text, font, brush, rect, format);
            }
        }

        private Rectangle RectFromModule(int left, int top, int right, int bottom)
        {
            return RectHelper.FromLTRB(Bounds.Left + left, Bounds.Top + top, Bounds.Left + right, Bounds.Top + bottom);
        }
    }
}
