using System.Collections.Generic;
using System.Drawing;

namespace JusungLevel_V2.Classes.Recording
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
                { "P1", RectFromModule(440, 70, 500, 105) },
                { "P2", RectFromModule(440, 115, 500, 150) },
                { "P3", RectFromModule(440, 155, 500, 190) },
                { "P4", RectFromModule(440, 202, 500, 237) }
            };
        }

        public void ResetChannelButtonRects()
        {
            ChannelButtonRects = new Dictionary<SensorChannelSelection, Rectangle>
            {
                { SensorChannelSelection.P1, RectFromModule(359, 15, 385, 41) },
                { SensorChannelSelection.P2, RectFromModule(389, 15, 415, 41) },
                { SensorChannelSelection.P3, RectFromModule(419, 15, 445, 41) },
                { SensorChannelSelection.P4, RectFromModule(449, 15, 475, 41) },
                { SensorChannelSelection.All, RectFromModule(479, 15, 513, 41) }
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

        public void SelectAll()
        {
            SelectedChannel = SensorChannelSelection.All;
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
            using (SolidBrush valueBrush = new SolidBrush(Color.FromArgb(0, 180, 255)))
            {
                DrawSelectedChannelButton(graphics);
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

        private void DrawSelectedChannelButton(Graphics graphics)
        {
            Image image = GetSelectedChannelButtonImage();
            if (image == null)
            {
                return;
            }

            graphics.DrawImage(image, ChannelButtonRects[SelectedChannel]);
        }

        private Image GetSelectedChannelButtonImage()
        {
            switch (SelectedChannel)
            {
                case SensorChannelSelection.P1:
                    return Properties.Resources.sensor_1_on;
                case SensorChannelSelection.P2:
                    return Properties.Resources.sensor_2_on;
                case SensorChannelSelection.P3:
                    return Properties.Resources.sensor_3_on;
                case SensorChannelSelection.P4:
                    return Properties.Resources.sensor_4_on;
                case SensorChannelSelection.All:
                    return Properties.Resources.sensor_all_on;
                default:
                    return null;
            }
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




