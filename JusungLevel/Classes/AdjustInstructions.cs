using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace JusungLevel.Classes
{
    public class AdjustInstructions
    {
        private const double DisplayEpsilon = 0.000001;
        private const double SpecRange = 0.10;
        private const double DirectionRange = 0.20;
        private readonly BoltAdjustment[] _boltAdjustments;

        public Rectangle Bounds { get; set; }

        public AdjustInstructions(int left, int top, int right, int bottom)
        {
            Bounds = RectHelper.FromLTRB(left, top, right, bottom);
            _boltAdjustments = new[]
            {
                new BoltAdjustment("P1", 10, new Rectangle(11, 167, 92, 30), new Rectangle(107, 167, 92, 30)),
                new BoltAdjustment("P2", 230, new Rectangle(10, 167, 92, 30), new Rectangle(106, 167, 92, 30)),
                new BoltAdjustment("P3", 449, new Rectangle(10, 167, 92, 30), new Rectangle(106, 167, 92, 30)),
                new BoltAdjustment("P4", 669, new Rectangle(10, 167, 92, 30), new Rectangle(106, 167, 92, 30))
            };
        }

        public void UpdateMeasurements(double p1, double p2, double p3, double p4, double average)
        {
            UpdateBolt(_boltAdjustments[0], p1, average);
            UpdateBolt(_boltAdjustments[1], p2, average);
            UpdateBolt(_boltAdjustments[2], p3, average);
            UpdateBolt(_boltAdjustments[3], p4, average);
        }

        public void ClearMeasurements()
        {
            foreach (BoltAdjustment adjustment in _boltAdjustments)
            {
                adjustment.HasMeasurement = false;
                adjustment.IsSpecIn = false;
                adjustment.RequiredAdjustment = 0.0;
                adjustment.Direction = AdjustmentDirection.None;
            }
        }

        public void Draw(Graphics graphics, Font baseFont)
        {
            graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;

            using (Font specFont = new Font(baseFont.FontFamily, 13F, FontStyle.Bold))
            using (Font amountFont = new Font(baseFont.FontFamily, 16F, FontStyle.Bold))
            using (Font buttonFont = new Font(baseFont.FontFamily, 13F, FontStyle.Bold))
            {
                foreach (BoltAdjustment adjustment in _boltAdjustments)
                {
                    DrawBoltAdjustment(graphics, adjustment, specFont, amountFont, buttonFont);
                }
            }
        }

        private void UpdateBolt(BoltAdjustment adjustment, double currentHeight, double average)
        {
            adjustment.HasMeasurement = !double.IsNaN(currentHeight) && !double.IsNaN(average);

            if (!adjustment.HasMeasurement)
            {
                adjustment.IsSpecIn = false;
                adjustment.RequiredAdjustment = 0.0;
                adjustment.Direction = AdjustmentDirection.None;
                return;
            }

            double lowerSpecLimit = average - SpecRange;
            double upperSpecLimit = average + SpecRange;
            double lowerDirectionLimit = average - DirectionRange;
            double upperDirectionLimit = average + DirectionRange;

            adjustment.IsSpecIn = lowerSpecLimit < currentHeight && currentHeight < upperSpecLimit;

            if (currentHeight <= lowerDirectionLimit)
            {
                adjustment.Direction = AdjustmentDirection.Up;
            }
            else if (currentHeight >= upperDirectionLimit)
            {
                adjustment.Direction = AdjustmentDirection.Down;
            }
            else
            {
                adjustment.Direction = AdjustmentDirection.None;
            }

            if (currentHeight <= lowerSpecLimit)
            {
                adjustment.RequiredAdjustment = lowerSpecLimit - currentHeight;
            }
            else if (currentHeight >= upperSpecLimit)
            {
                adjustment.RequiredAdjustment = upperSpecLimit - currentHeight;
            }
            else
            {
                adjustment.RequiredAdjustment = 0.0;
            }
        }

        private void DrawBoltAdjustment(Graphics graphics, BoltAdjustment adjustment, Font specFont, Font amountFont, Font buttonFont)
        {
            Rectangle specRect = RectFromModule(adjustment.Left + 40, 85, adjustment.Left + 165, 110);
            Rectangle amountRect = RectFromModule(adjustment.Left + 8, 124, adjustment.Left + 200, 153);
            Rectangle upRect = RectFromModule(adjustment.Left, adjustment.UpButtonRect);
            Rectangle downRect = RectFromModule(adjustment.Left, adjustment.DownButtonRect);

            Color specColor = adjustment.HasMeasurement && adjustment.IsSpecIn
                ? Color.FromArgb(0, 180, 255)
                : Color.FromArgb(120, 126, 130);
            Color amountColor = GetAmountColor(adjustment.RequiredAdjustment);

            using (SolidBrush backgroundBrush = new SolidBrush(Color.FromArgb(42, 47, 59)))
            {
                graphics.FillRectangle(backgroundBrush, specRect);
                graphics.FillRectangle(backgroundBrush, amountRect);
            }

            DrawCenteredText(graphics, "Spec In", specFont, specColor, specRect);
            DrawCenteredText(graphics, FormatAdjustment(adjustment.RequiredAdjustment), amountFont, amountColor, amountRect);
            bool blinkOn = DateTime.Now.Second % 2 == 0;
            bool upActive = adjustment.Direction == AdjustmentDirection.Up && blinkOn;
            bool downActive = adjustment.Direction == AdjustmentDirection.Down && blinkOn;

            DrawDirectionButton(graphics, upRect, "UP", upActive, true, buttonFont);
            DrawDirectionButton(graphics, downRect, "DOWN", downActive, false, buttonFont);
        }

        private Color GetAmountColor(double adjustment)
        {
            if (adjustment > DisplayEpsilon)
            {
                return Color.FromArgb(130, 220, 65);
            }

            if (adjustment < -DisplayEpsilon)
            {
                return Color.FromArgb(255, 125, 35);
            }

            return Color.FromArgb(150, 150, 150);
        }

        private string FormatAdjustment(double adjustment)
        {
            if (Math.Abs(adjustment) <= DisplayEpsilon)
            {
                return "0.00mm";
            }

            return adjustment.ToString("+0.00;-0.00") + "mm";
        }

        private Rectangle RectFromModule(int left, int top, int right, int bottom)
        {
            return RectHelper.FromLTRB(Bounds.Left + left, Bounds.Top + top, Bounds.Left + right, Bounds.Top + bottom);
        }

        private Rectangle RectFromModule(int moduleLeft, Rectangle relativeRect)
        {
            return new Rectangle(
                Bounds.Left + moduleLeft + relativeRect.Left,
                Bounds.Top + relativeRect.Top,
                relativeRect.Width,
                relativeRect.Height);
        }

        private void DrawDirectionButton(Graphics graphics, Rectangle rect, string text, bool active, bool isUp, Font font)
        {
            Color topColor;
            Color bottomColor;
            Color arrowColor;

            if (active && isUp)
            {
                topColor = Color.FromArgb(185, 235, 135);
                bottomColor = Color.FromArgb(75, 160, 35);
                arrowColor = Color.FromArgb(85, 160, 45);
            }
            else if (active)
            {
                topColor = Color.FromArgb(255, 185, 95);
                bottomColor = Color.FromArgb(235, 100, 15);
                arrowColor = Color.FromArgb(220, 90, 20);
            }
            else
            {
                topColor = Color.FromArgb(235, 238, 238);
                bottomColor = Color.FromArgb(150, 155, 158);
                arrowColor = Color.FromArgb(175, 178, 180);
            }

            using (LinearGradientBrush brush = new LinearGradientBrush(rect, topColor, bottomColor, LinearGradientMode.Vertical))
            using (Pen borderPen = new Pen(Color.FromArgb(90, 100, 105)))
            {
                graphics.FillRectangle(brush, rect);
                graphics.DrawRectangle(borderPen, rect);
            }

            Rectangle textRect = new Rectangle(rect.Left + 4, rect.Top, rect.Width - 34, rect.Height);
            DrawText(graphics, text, font, Color.White, textRect, StringAlignment.Near);
            DrawArrow(graphics, new Rectangle(rect.Right - 30, rect.Top + 9, 20, rect.Height - 18), arrowColor, isUp);
        }

        private void DrawArrow(Graphics graphics, Rectangle rect, Color color, bool isUp)
        {
            using (SolidBrush brush = new SolidBrush(color))
            {
                int shaftWidth = Math.Max(6, rect.Width / 3);
                int shaftLeft = rect.Left + (rect.Width - shaftWidth) / 2;

                if (isUp)
                {
                    Point[] head =
                    {
                        new Point(rect.Left, rect.Top + rect.Height / 2),
                        new Point(rect.Left + rect.Width / 2, rect.Top),
                        new Point(rect.Right, rect.Top + rect.Height / 2)
                    };
                    graphics.FillPolygon(brush, head);
                    graphics.FillRectangle(brush, shaftLeft, rect.Top + rect.Height / 2, shaftWidth, rect.Height / 2);
                }
                else
                {
                    graphics.FillRectangle(brush, shaftLeft, rect.Top, shaftWidth, rect.Height / 2);
                    Point[] head =
                    {
                        new Point(rect.Left, rect.Top + rect.Height / 2),
                        new Point(rect.Right, rect.Top + rect.Height / 2),
                        new Point(rect.Left + rect.Width / 2, rect.Bottom)
                    };
                    graphics.FillPolygon(brush, head);
                }
            }
        }

        private void DrawCenteredText(Graphics graphics, string text, Font font, Color color, Rectangle rect)
        {
            DrawText(graphics, text, font, color, rect, StringAlignment.Center);
        }

        private void DrawText(Graphics graphics, string text, Font font, Color color, Rectangle rect, StringAlignment alignment)
        {
            using (SolidBrush brush = new SolidBrush(color))
            using (StringFormat format = new StringFormat())
            {
                format.Alignment = alignment;
                format.LineAlignment = StringAlignment.Center;
                format.Trimming = StringTrimming.EllipsisCharacter;
                format.FormatFlags = StringFormatFlags.NoWrap;

                graphics.DrawString(text, font, brush, rect, format);
            }
        }

        private class BoltAdjustment
        {
            public BoltAdjustment(string name, int left, Rectangle upButtonRect, Rectangle downButtonRect)
            {
                Name = name;
                Left = left;
                UpButtonRect = upButtonRect;
                DownButtonRect = downButtonRect;
                IsSpecIn = true;
            }

            public string Name { get; private set; }
            public int Left { get; private set; }
            public Rectangle UpButtonRect { get; private set; }
            public Rectangle DownButtonRect { get; private set; }
            public bool HasMeasurement { get; set; }
            public bool IsSpecIn { get; set; }
            public double RequiredAdjustment { get; set; }
            public AdjustmentDirection Direction { get; set; }
        }

        private enum AdjustmentDirection
        {
            None,
            Up,
            Down
        }
    }
}
