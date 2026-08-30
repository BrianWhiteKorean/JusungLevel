using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace JusungLevel.Classes
{
    public class HeightMap
    {
        private const double DefaultTargetValue = 5.00;
        private const double ScaleHalfRange = 0.50;

        public Rectangle Bounds { get; set; }
        public Rectangle MapRect { get; private set; }
        public Dictionary<string, PointData> Points { get; private set; }
        public Dictionary<string, Rectangle> ValueRects { get; private set; }
        public Dictionary<string, Rectangle> LabelRects { get; private set; }
        public Dictionary<string, Rectangle> LegendValueRects { get; private set; }
        public double TargetValue { get; private set; }
        public double MinValue
        {
            get { return TargetValue - ScaleHalfRange; }
        }
        public double MaxValue
        {
            get { return TargetValue + ScaleHalfRange; }
        }

        public HeightMap(int left, int top, int right, int bottom)
        {
            Bounds = RectHelper.FromLTRB(left, top, right, bottom);
            TargetValue = DefaultTargetValue;

            Points = new Dictionary<string, PointData>
            {
                { "P1", new PointData("P1", double.NaN) },
                { "P2", new PointData("P2", double.NaN) },
                { "P3", new PointData("P3", double.NaN) },
                { "P4", new PointData("P4", double.NaN) }
            };

            ResetLayout();
        }

        public void ResetLayout()
        {
            MapRect = RectFromModule(181, 46, 429, 231);

            LabelRects = new Dictionary<string, Rectangle>
            {
                { "P1", RectFromMap(24, 6, 54, 36) },
                { "P2", RectFromMap(196, 6, 226, 36) },
                { "P3", RectFromMap(196, 128, 226, 158) },
                { "P4", RectFromMap(24, 128, 54, 158) }
            };

            ValueRects = new Dictionary<string, Rectangle>
            {
                { "P1", RectFromMap(20, 40, 82, 84) },
                { "P2", RectFromMap(166, 40, 228, 84) },
                { "P3", RectFromMap(166, 148, 228, 190) },
                { "P4", RectFromMap(20, 148, 82, 190) }
            };

            LegendValueRects = new Dictionary<string, Rectangle>
            {
                { "Max", RectFromModule(104, 52, 150, 75) },
                { "Target", RectFromModule(104, 121, 150, 144) },
                { "Min", RectFromModule(104, 213, 150, 236) }
            };
        }

        public void SetMapRect(int left, int top, int right, int bottom)
        {
            MapRect = RectHelper.FromLTRB(left, top, right, bottom);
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

        public void SetLabelRect(string name, int left, int top, int right, int bottom)
        {
            SetLabelRect(name, RectHelper.FromLTRB(left, top, right, bottom));
        }

        public void SetLabelRect(string name, Rectangle rect)
        {
            if (LabelRects.ContainsKey(name))
            {
                LabelRects[name] = rect;
            }
        }

        public void UpdateValue(string name, double newValue)
        {
            if (Points.ContainsKey(name))
            {
                Points[name].Value = newValue;
            }
        }

        public void UpdateScaleTarget(double targetValue)
        {
            TargetValue = targetValue;
        }

        public void Draw(Graphics graphics, Font baseFont)
        {
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            DrawLegendValues(graphics, baseFont);
            DrawGradientMap(graphics);
            DrawGridLines(graphics);
            DrawPointTexts(graphics, baseFont);
        }

        private Rectangle RectFromModule(int left, int top, int right, int bottom)
        {
            return RectHelper.FromLTRB(Bounds.Left + left, Bounds.Top + top, Bounds.Left + right, Bounds.Top + bottom);
        }

        private Rectangle RectFromMap(int left, int top, int right, int bottom)
        {
            return RectHelper.FromLTRB(MapRect.Left + left, MapRect.Top + top, MapRect.Left + right, MapRect.Top + bottom);
        }

        private void DrawGradientMap(Graphics graphics)
        {
            if (!HasAllValidValues())
            {
                using (SolidBrush brush = new SolidBrush(Color.FromArgb(18, 32, 36)))
                {
                    graphics.FillRectangle(brush, MapRect);
                }

                return;
            }

            using (Bitmap bitmap = new Bitmap(MapRect.Width, MapRect.Height))
            {
                for (int y = 0; y < bitmap.Height; y++)
                {
                    double v = bitmap.Height <= 1 ? 0 : (double)y / (bitmap.Height - 1);

                    for (int x = 0; x < bitmap.Width; x++)
                    {
                        double u = bitmap.Width <= 1 ? 0 : (double)x / (bitmap.Width - 1);
                        double value = BilinearValue(u, v);

                        bitmap.SetPixel(x, y, GetSpectrumColor(value));
                    }
                }

                graphics.DrawImage(bitmap, MapRect);
            }
        }

        private double BilinearValue(double u, double v)
        {
            double top = Lerp(Points["P1"].Value, Points["P2"].Value, u);
            double bottom = Lerp(Points["P4"].Value, Points["P3"].Value, u);

            return Lerp(top, bottom, v);
        }

        private double Lerp(double start, double end, double amount)
        {
            return start + ((end - start) * amount);
        }

        private Color GetSpectrumColor(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value))
            {
                return Color.FromArgb(18, 32, 36);
            }

            double ratio = (value - MinValue) / (MaxValue - MinValue);
            ratio = Math.Max(0.0, Math.Min(1.0, ratio));

            if (ratio < 0.25)
            {
                return Blend(Color.FromArgb(0, 95, 230), Color.FromArgb(0, 185, 220), ratio / 0.25);
            }

            if (ratio < 0.50)
            {
                return Blend(Color.FromArgb(0, 185, 220), Color.FromArgb(145, 215, 45), (ratio - 0.25) / 0.25);
            }

            if (ratio < 0.75)
            {
                return Blend(Color.FromArgb(145, 215, 45), Color.FromArgb(255, 230, 0), (ratio - 0.50) / 0.25);
            }

            return Blend(Color.FromArgb(255, 230, 0), Color.FromArgb(245, 35, 25), (ratio - 0.75) / 0.25);
        }

        private Color Blend(Color start, Color end, double amount)
        {
            amount = Math.Max(0.0, Math.Min(1.0, amount));

            int r = ClampColor((int)Math.Round(Lerp(start.R, end.R, amount)));
            int g = ClampColor((int)Math.Round(Lerp(start.G, end.G, amount)));
            int b = ClampColor((int)Math.Round(Lerp(start.B, end.B, amount)));

            return Color.FromArgb(r, g, b);
        }

        private static int ClampColor(int value)
        {
            return Math.Max(0, Math.Min(255, value));
        }

        private void DrawGridLines(Graphics graphics)
        {
            using (Pen gridPen = new Pen(Color.FromArgb(160, 30, 30, 30), 1))
            using (Pen borderPen = new Pen(Color.FromArgb(110, 255, 255, 255), 1))
            {
                gridPen.DashStyle = DashStyle.Dash;

                int centerX = MapRect.Left + (MapRect.Width / 2);
                int centerY = MapRect.Top + (MapRect.Height / 2);

                graphics.DrawLine(gridPen, centerX, MapRect.Top, centerX, MapRect.Bottom);
                graphics.DrawLine(gridPen, MapRect.Left, centerY, MapRect.Right, centerY);
                graphics.DrawRectangle(borderPen, MapRect);
            }
        }

        private void DrawPointTexts(Graphics graphics, Font baseFont)
        {
            using (Font labelFont = new Font(baseFont.FontFamily, 13F, FontStyle.Bold))
            using (Font valueFont = new Font(baseFont.FontFamily, 13F, FontStyle.Bold))
            using (SolidBrush labelBrush = new SolidBrush(Color.FromArgb(238, 238, 238)))
            using (SolidBrush valueBrush = new SolidBrush(Color.Black))
            {
                DrawLabel(graphics, "P1", labelFont, labelBrush);
                DrawLabel(graphics, "P2", labelFont, labelBrush);
                DrawLabel(graphics, "P3", labelFont, labelBrush);
                DrawLabel(graphics, "P4", labelFont, labelBrush);

                DrawValue(graphics, "P1", valueFont, valueBrush);
                DrawValue(graphics, "P2", valueFont, valueBrush);
                DrawValue(graphics, "P3", valueFont, valueBrush);
                DrawValue(graphics, "P4", valueFont, valueBrush);
            }
        }

        private void DrawLegendValues(Graphics graphics, Font baseFont)
        {
            using (Font font = new Font(baseFont.FontFamily, 12F, FontStyle.Regular))
            using (SolidBrush backgroundBrush = new SolidBrush(Color.FromArgb(3, 10, 13)))
            using (SolidBrush valueBrush = new SolidBrush(Color.White))
            {
                DrawLegendValue(graphics, "Max", MaxValue, font, backgroundBrush, valueBrush);
                DrawLegendValue(graphics, "Target", TargetValue, font, backgroundBrush, valueBrush);
                DrawLegendValue(graphics, "Min", MinValue, font, backgroundBrush, valueBrush);
            }
        }

        private void DrawLegendValue(Graphics graphics, string name, double value, Font font, Brush backgroundBrush, Brush valueBrush)
        {
            Rectangle rect = LegendValueRects[name];

            graphics.FillRectangle(backgroundBrush, rect);
            DrawText(graphics, value.ToString("0.00"), font, valueBrush, rect, StringAlignment.Near);
        }

        private void DrawLabel(Graphics graphics, string name, Font font, Brush brush)
        {
            Rectangle rect = LabelRects[name];

            using (SolidBrush markerBrush = new SolidBrush(Color.FromArgb(238, 238, 238)))
            using (Pen markerPen = new Pen(Color.White, 1))
            {
                graphics.FillEllipse(markerBrush, rect);
                graphics.DrawEllipse(markerPen, rect);
            }

            DrawText(graphics, name, font, Brushes.Black, rect, StringAlignment.Center);
        }

        private void DrawValue(Graphics graphics, string name, Font font, Brush brush)
        {
            double value = Points[name].Value;
            DrawText(graphics, double.IsNaN(value) ? "NaN" : value.ToString("0.00"), font, brush, ValueRects[name], StringAlignment.Center);
        }

        private bool HasAllValidValues()
        {
            return IsValidValue("P1")
                && IsValidValue("P2")
                && IsValidValue("P3")
                && IsValidValue("P4");
        }

        private bool IsValidValue(string name)
        {
            double value = Points[name].Value;
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }

        private void DrawText(Graphics graphics, string text, Font font, Brush brush, Rectangle rect, StringAlignment alignment)
        {
            using (StringFormat format = new StringFormat())
            {
                format.Alignment = alignment;
                format.LineAlignment = StringAlignment.Center;
                format.Trimming = StringTrimming.EllipsisCharacter;

                graphics.DrawString(text, font, brush, rect, format);
            }
        }
    }
}
