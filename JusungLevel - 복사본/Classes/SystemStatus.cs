using System.Collections.Generic;
using System.Drawing;

namespace JusungLevel.Classes
{
    public class SystemStatus
    {
        public Rectangle Bounds { get; set; }
        public Dictionary<string, Rectangle> ValueRects { get; private set; }
        public bool SensorOk { get; private set; }
        public bool ControllerOk { get; private set; }
        public bool CommunicationOk { get; private set; }

        public SystemStatus(int left, int top, int right, int bottom)
        {
            Bounds = RectHelper.FromLTRB(left, top, right, bottom);
            SensorOk = false;
            ControllerOk = true;
            CommunicationOk = false;

            ResetValueRects();
        }

        public void ResetValueRects()
        {
            ValueRects = new Dictionary<string, Rectangle>
            {
                { "SensorStatus", RectFromModule(372, 20, 470, 43) },
                { "Controller", RectFromModule(372, 46, 470, 69) },
                { "Communication", RectFromModule(372, 72, 470, 95) }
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

        public void UpdateStatus(bool sensorOk, bool communicationOk)
        {
            SensorOk = sensorOk;
            CommunicationOk = communicationOk;
        }

        public void UpdateControllerStatus(bool controllerOk)
        {
            ControllerOk = controllerOk;
        }

        public void Draw(Graphics graphics, Font baseFont)
        {
            graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            using (Font valueFont = new Font(baseFont.FontFamily, 9F, FontStyle.Regular))
            using (SolidBrush backgroundBrush = new SolidBrush(Color.FromArgb(0, 14, 22)))
            using (SolidBrush textBrush = new SolidBrush(Color.White))
            using (SolidBrush okBrush = new SolidBrush(Color.FromArgb(28, 175, 18)))
            using (SolidBrush ngBrush = new SolidBrush(Color.FromArgb(230, 38, 30)))
            {
                DrawStatus(graphics, "SensorStatus", SensorOk, valueFont, backgroundBrush, textBrush, okBrush, ngBrush);
                DrawStatus(graphics, "Controller", ControllerOk, valueFont, backgroundBrush, textBrush, okBrush, ngBrush);
                DrawStatus(graphics, "Communication", CommunicationOk, valueFont, backgroundBrush, textBrush, okBrush, ngBrush);
            }
        }

        private Rectangle RectFromModule(int left, int top, int right, int bottom)
        {
            return RectHelper.FromLTRB(Bounds.Left + left, Bounds.Top + top, Bounds.Left + right, Bounds.Top + bottom);
        }

        private void DrawStatus(Graphics graphics, string name, bool isOk, Font font, Brush backgroundBrush, Brush textBrush, Brush okBrush, Brush ngBrush)
        {
            Rectangle rect = ValueRects[name];
            graphics.FillRectangle(backgroundBrush, Rectangle.Inflate(rect, 3, 0));

            int circleSize = 12;
            Rectangle circleRect = new Rectangle(rect.Left, rect.Top + (rect.Height - circleSize) / 2, circleSize, circleSize);
            graphics.FillEllipse(isOk ? okBrush : ngBrush, circleRect);

            Rectangle textRect = new Rectangle(circleRect.Right + 8, rect.Top, rect.Width - circleSize - 8, rect.Height);
            DrawText(graphics, isOk ? "OK" : "NG", font, textBrush, textRect);
        }

        private void DrawText(Graphics graphics, string text, Font font, Brush brush, Rectangle rect)
        {
            using (StringFormat format = new StringFormat())
            {
                format.Alignment = StringAlignment.Near;
                format.LineAlignment = StringAlignment.Center;
                format.Trimming = StringTrimming.EllipsisCharacter;

                graphics.DrawString(text, font, brush, rect, format);
            }
        }
    }
}
