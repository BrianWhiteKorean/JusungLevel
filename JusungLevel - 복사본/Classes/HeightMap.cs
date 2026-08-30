using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace JusungLevel.Classes
{
    public class HeightMap
    {
        private const double MinValue = 4.50;
        private const double MaxValue = 5.50;

        public Rectangle Bounds { get; set; }
        public Rectangle MapRect { get; private set; }
        public Dictionary<string, PointData> Points { get; private set; }
        public Dictionary<string, Rectangle> ValueRects { get; private set; }
        public Dictionary<string, Rectangle> LabelRects { get; private set; }

        public HeightMap(int left, int top, int right, int bottom)
        {
            Bounds = RectHelper.FromLTRB(left, top, right, bottom);

            Points = new Dictionary<string, PointData>
            {
                { "P1", new PointData("P1", 5.00) },
                { "P2", new PointData("P2", 5.00) },
                { "P3", new PointData("P3", 5.00) },
                { "P4", new PointData("P4", 5.00) }
            };

            ResetLayout();
        }

        public void ResetLayout()
        {
            MapRect = RectFromModule(160, 40, 437, 247);

            LabelRects = new Dictionary<string, Rectangle>
            {
                { "P1", RectFromMap(10, 10, 40, 40) },
                { "P2", RectFromMap(230, 10, 260, 40) },
                { "P3", RectFromMap(10, 150, 40, 180) },
                { "P4", RectFromMap(230, 150, 260, 180) }
            };

            ValueRects = new Dictionary<string, Rectangle>
            {
                { "P1", RectFromMap(20, 40, 82, 84) },
                { "P2", RectFromMap(210, 40, 271, 84) },
                { "P3", RectFromMap(20, 170, 82, 220) },
                { "P4", RectFromMap(210, 170, 271, 220) }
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

        public void Draw(Graphics graphics, Font baseFont)
        {
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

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
            double bottom = Lerp(Points["P3"].Value, Points["P4"].Value, u);

            return Lerp(top, bottom, v);
        }

        private double Lerp(double start, double end, double amount)
        {
            return start + ((end - start) * amount);
        }

        private Color GetSpectrumColor(double value)
        {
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
            int r = (int)Math.Round(Lerp(start.R, end.R, amount));
            int g = (int)Math.Round(Lerp(start.G, end.G, amount));
            int b = (int)Math.Round(Lerp(start.B, end.B, amount));

            return Color.FromArgb(r, g, b);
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
            DrawText(graphics, Points[name].Value.ToString("0.00"), font, brush, ValueRects[name], StringAlignment.Center);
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
