using System.Collections.Generic;
using System.Drawing;

namespace JusungLevel.Classes
{
    public class SensorReadings
    {
        public Rectangle Bounds { get; set; }
        public Dictionary<string, PointData> Points { get; private set; }
        public Dictionary<string, Rectangle> ValueRects { get; private set; }
        public Dictionary<SensorChannelSelection, Rectangle> ChannelButtonRects { get; private set; }
        public SensorChannelSelection SelectedChannel { get; private set; }

        public SensorReadings(int left, int top, int right, int bottom)
        {
            Bounds = RectHelper.FromLTRB(left, top, right, bottom);
            SelectedChannel = SensorChannelSelection.All;

            Points = new Dictionary<string, PointData>
            {
                { "P1", new PointData("P1", double.NaN) },
                { "P2", new PointData("P2", double.NaN) },
                { "P3", new PointData("P3", double.NaN) },
                { "P4", new PointData("P4", double.NaN) }
            };

            ResetValueRects();
            ResetChannelButtonRects();
        }

        public void ResetValueRects()
        {
            ValueRects = new Dictionary<string, Rectangle>
            {
                { "P1", RectFromModule(510, 60, 586, 86) },
                { "P2", RectFromModule(510, 104, 586, 130) },
                { "P3", RectFromModule(510, 148, 586, 174) },
                { "P4", RectFromModule(510, 192, 586, 218) }
            };
        }

        public void ResetChannelButtonRects()
        {
            ChannelButtonRects = new Dictionary<SensorChannelSelection, Rectangle>
            {
                { SensorChannelSelection.P1, RectFromModule(440, 5, 467, 31) },
                { SensorChannelSelection.P2, RectFromModule(470, 5, 497, 31) },
                { SensorChannelSelection.P3, RectFromModule(500, 5, 527, 31) },
                { SensorChannelSelection.P4, RectFromModule(530, 5, 557, 31) },
                { SensorChannelSelection.All, RectFromModule(560, 5, 596, 31) }
            };
        }

        public bool HandleClick(Point location)
        {
            foreach (var buttonRect in ChannelButtonRects)
            {
                if (buttonRect.Value.Contains(location))
                {
                    SelectedChannel = buttonRect.Key;
                    return true;
                }
            }

            return false;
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
            using (Font buttonFont = new Font(baseFont.FontFamily, 8F, FontStyle.Bold))
            using (SolidBrush valueBrush = new SolidBrush(Color.FromArgb(0, 180, 255)))
            {
                DrawChannelButtons(graphics, buttonFont);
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
                format.FormatFlags = StringFormatFlags.NoWrap;

                double value = Points[name].Value;
                string text = double.IsNaN(value) ? "NaN" : value.ToString("0.000");

                using (SolidBrush backgroundBrush = new SolidBrush(Color.FromArgb(14, 24, 42)))
                {
                    graphics.FillRectangle(backgroundBrush, ValueRects[name]);
                }

                DrawFittedValueText(graphics, text, font, brush, ValueRects[name], format);
            }
        }

        private void DrawFittedValueText(Graphics graphics, string text, Font baseFont, Brush brush, Rectangle rect, StringFormat format)
        {
            float fontSize = baseFont.Size;

            while (fontSize > 9F)
            {
                using (Font testFont = new Font(baseFont.FontFamily, fontSize, baseFont.Style))
                {
                    if (graphics.MeasureString(text, testFont).Width <= rect.Width)
                    {
                        graphics.DrawString(text, testFont, brush, rect, format);
                        return;
                    }
                }

                fontSize -= 0.5F;
            }

            using (Font fittedFont = new Font(baseFont.FontFamily, fontSize, baseFont.Style))
            {
                graphics.DrawString(text, fittedFont, brush, rect, format);
            }
        }

        private void DrawChannelButtons(Graphics graphics, Font font)
        {
            using (SolidBrush selectedBrush = new SolidBrush(Color.FromArgb(0, 110, 190)))
            using (SolidBrush normalBrush = new SolidBrush(Color.FromArgb(48, 56, 64)))
            using (SolidBrush textBrush = new SolidBrush(Color.White))
            using (Pen borderPen = new Pen(Color.FromArgb(90, 110, 125)))
            using (StringFormat format = new StringFormat())
            {
                format.Alignment = StringAlignment.Center;
                format.LineAlignment = StringAlignment.Center;

                foreach (var buttonRect in ChannelButtonRects)
                {
                    bool selected = buttonRect.Key == SelectedChannel;
                    Rectangle rect = buttonRect.Value;
                    graphics.FillRectangle(selected ? selectedBrush : normalBrush, rect);
                    graphics.DrawRectangle(borderPen, rect);
                    graphics.DrawString(GetChannelButtonText(buttonRect.Key), font, textBrush, rect, format);
                }
            }
        }

        private static string GetChannelButtonText(SensorChannelSelection channel)
        {
            if (channel == SensorChannelSelection.All)
                return "ALL";

            return ((int)channel).ToString();
        }
    }

    public enum SensorChannelSelection
    {
        P1 = 1,
        P2 = 2,
        P3 = 3,
        P4 = 4,
        All = 0
    }
}
