using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace JusungLevel_V2.Classes
{
    public class ZeroCalibrationModule
    {
        public Rectangle Bounds { get; set; }
        public Dictionary<string, PointData> Points { get; private set; }
        public Rectangle ButtonBounds { get; private set; }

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

            UpdateLayout();
        }

        public void UpdateLayout()
        {
            int btnWidth = (int)(Bounds.Width * 0.87);
            int btnHeight = (int)(Bounds.Height * 0.18);
            int btnX = Bounds.X + (Bounds.Width - btnWidth) / 2;
            int btnY = Bounds.Y + (int)(Bounds.Height * 0.63);

            ButtonBounds = new Rectangle(btnX, btnY, btnWidth, btnHeight);
        }

        public void UpdateValue(string name, double newValue)
        {
            if (Points.ContainsKey(name))
            {
                Points[name].Value = newValue;
            }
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
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            using (GraphicsPath modulePath = CreateRoundRectPath(Bounds, 8))
            using (SolidBrush backgroundBrush = new SolidBrush(Color.FromArgb(170, 0, 18, 28)))
            using (Pen borderPen = new Pen(Color.FromArgb(0, 174, 255), 2))
            {
                graphics.FillPath(backgroundBrush, modulePath);
                graphics.DrawPath(borderPen, modulePath);
            }

            DrawHeader(graphics, baseFont);
            DrawValues(graphics, baseFont);
            DrawButton(graphics, baseFont);
            DrawGuideText(graphics, baseFont);
        }

        private void DrawHeader(Graphics graphics, Font baseFont)
        {
            int circleSize = Math.Max(24, (int)(Bounds.Height * 0.13));
            Rectangle circleRect = new Rectangle(Bounds.X + 16, Bounds.Y + 10, circleSize, circleSize);

            using (SolidBrush circleBrush = new SolidBrush(Color.FromArgb(22, 139, 236)))
            using (Pen circlePen = new Pen(Color.FromArgb(0, 95, 190), 1))
            using (Font numberFont = new Font(baseFont.FontFamily, 13F, FontStyle.Bold))
            using (Font titleFont = new Font(baseFont.FontFamily, 15F, FontStyle.Bold))
            using (SolidBrush whiteBrush = new SolidBrush(Color.White))
            using (SolidBrush cyanBrush = new SolidBrush(Color.FromArgb(40, 190, 255)))
            {
                graphics.FillEllipse(circleBrush, circleRect);
                graphics.DrawEllipse(circlePen, circleRect);
                DrawString(graphics, "1", numberFont, whiteBrush, circleRect, StringAlignment.Center);

                Rectangle titleRect = new Rectangle(circleRect.Right + 12, Bounds.Y + 9, Bounds.Width - circleSize - 40, circleSize + 4);
                DrawString(graphics, "ZERO CALIBRATION", titleFont, cyanBrush, titleRect, StringAlignment.Near);
            }
        }

        private void DrawValues(Graphics graphics, Font baseFont)
        {
            Rectangle subTitleRect = new Rectangle(Bounds.X, Bounds.Y + 55, Bounds.Width, 25);
            Rectangle separatorRect = new Rectangle(Bounds.X + Bounds.Width / 2 - 1, Bounds.Y + 90, 2, 56);

            using (Font titleFont = new Font(baseFont.FontFamily, 11F, FontStyle.Bold))
            using (Font labelFont = new Font(baseFont.FontFamily, 14F, FontStyle.Bold))
            using (Font valueFont = new Font(baseFont.FontFamily, 14F, FontStyle.Bold))
            using (SolidBrush whiteBrush = new SolidBrush(Color.White))
            using (SolidBrush cyanBrush = new SolidBrush(Color.FromArgb(0, 180, 255)))
            using (SolidBrush separatorBrush = new SolidBrush(Color.FromArgb(120, 210, 230, 240)))
            {
                DrawString(graphics, "Current Zero Offset (mm)", titleFont, whiteBrush, subTitleRect, StringAlignment.Center);
                graphics.FillRectangle(separatorBrush, separatorRect);

                DrawPoint(graphics, "P1", Bounds.X + 34, Bounds.Y + 88, labelFont, valueFont, whiteBrush, cyanBrush);
                DrawPoint(graphics, "P2", Bounds.X + 176, Bounds.Y + 88, labelFont, valueFont, whiteBrush, cyanBrush);
                DrawPoint(graphics, "P3", Bounds.X + 34, Bounds.Y + 123, labelFont, valueFont, whiteBrush, cyanBrush);
                DrawPoint(graphics, "P4", Bounds.X + 176, Bounds.Y + 123, labelFont, valueFont, whiteBrush, cyanBrush);
            }
        }

        private void DrawPoint(Graphics graphics, string name, int x, int y, Font labelFont, Font valueFont, Brush labelBrush, Brush valueBrush)
        {
            Rectangle labelRect = new Rectangle(x, y, 40, 24);
            Rectangle valueRect = new Rectangle(x + 46, y, 70, 24);

            DrawString(graphics, name, labelFont, labelBrush, labelRect, StringAlignment.Near);
            DrawString(graphics, Points[name].Value.ToString("0.00"), valueFont, valueBrush, valueRect, StringAlignment.Near);
        }

        private void DrawButton(Graphics graphics, Font baseFont)
        {
            using (GraphicsPath buttonPath = CreateRoundRectPath(ButtonBounds, 5))
            using (LinearGradientBrush buttonBrush = new LinearGradientBrush(ButtonBounds, Color.FromArgb(0, 139, 255), Color.FromArgb(0, 75, 177), LinearGradientMode.Vertical))
            using (Pen buttonPen = new Pen(Color.FromArgb(0, 52, 140), 1))
            using (Font buttonFont = new Font(baseFont.FontFamily, 14F, FontStyle.Bold))
            using (SolidBrush whiteBrush = new SolidBrush(Color.White))
            {
                graphics.FillPath(buttonBrush, buttonPath);
                graphics.DrawPath(buttonPen, buttonPath);

                DrawTargetIcon(graphics, new Rectangle(ButtonBounds.X + 78, ButtonBounds.Y + 10, 24, 24), whiteBrush);
                DrawString(graphics, "Zero Cal", buttonFont, whiteBrush, new Rectangle(ButtonBounds.X + 112, ButtonBounds.Y, 120, ButtonBounds.Height), StringAlignment.Near);
            }
        }

        private void DrawGuideText(Graphics graphics, Font baseFont)
        {
            Rectangle guideRect = new Rectangle(Bounds.X, Bounds.Bottom - 36, Bounds.Width, 24);

            using (Font guideFont = new Font(baseFont.FontFamily, 10F, FontStyle.Bold))
            using (SolidBrush guideBrush = new SolidBrush(Color.FromArgb(225, 225, 225)))
            {
                DrawString(graphics, "湲곗?硫댁뿉??0??蹂댁젙 ???ъ슜?섏꽭??", guideFont, guideBrush, guideRect, StringAlignment.Center);
            }
        }

        private void DrawString(Graphics graphics, string text, Font font, Brush brush, Rectangle rect, StringAlignment alignment)
        {
            using (StringFormat format = new StringFormat())
            {
                format.Alignment = alignment;
                format.LineAlignment = StringAlignment.Center;
                format.Trimming = StringTrimming.EllipsisCharacter;

                graphics.DrawString(text, font, brush, rect, format);
            }
        }

        private void DrawTargetIcon(Graphics graphics, Rectangle rect, Brush brush)
        {
            int centerX = rect.X + rect.Width / 2;
            int centerY = rect.Y + rect.Height / 2;
            int radius = Math.Min(rect.Width, rect.Height) / 3;

            using (Pen iconPen = new Pen(((SolidBrush)brush).Color, 3))
            {
                graphics.DrawEllipse(iconPen, centerX - radius, centerY - radius, radius * 2, radius * 2);
                graphics.DrawLine(iconPen, centerX - radius - 5, centerY, centerX - radius + 2, centerY);
                graphics.DrawLine(iconPen, centerX + radius - 2, centerY, centerX + radius + 5, centerY);
                graphics.DrawLine(iconPen, centerX, centerY - radius - 5, centerX, centerY - radius + 2);
                graphics.DrawLine(iconPen, centerX, centerY + radius - 2, centerX, centerY + radius + 5);
            }
        }

        private GraphicsPath CreateRoundRectPath(Rectangle rect, int radius)
        {
            int diameter = radius * 2;
            GraphicsPath path = new GraphicsPath();

            path.AddArc(rect.X, rect.Y, diameter, diameter, 180, 90);
            path.AddArc(rect.Right - diameter, rect.Y, diameter, diameter, 270, 90);
            path.AddArc(rect.Right - diameter, rect.Bottom - diameter, diameter, diameter, 0, 90);
            path.AddArc(rect.X, rect.Bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();

            return path;
        }
    }
}




