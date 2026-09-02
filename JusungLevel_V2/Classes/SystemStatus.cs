using System.Collections.Generic;
using System.Drawing;

namespace JusungLevel_V2.Classes
{
    public enum SystemStatusOwner
    {
        Recording,
        Flatness
    }

    public class SystemStatus
    {
        private static readonly object CommunicationOwnerLock = new object();
        private static SystemStatusOwner? _communicationOwner;

        public Rectangle Bounds { get; set; }
        public Dictionary<string, Rectangle> ValueRects { get; private set; }
        public SystemStatusOwner Owner { get; private set; }
        public bool SensorOk { get; private set; }
        public bool ControllerOk { get; private set; }
        public bool CommunicationOk { get; private set; }

        public SystemStatus(int left, int top, int right, int bottom)
            : this(left, top, right, bottom, SystemStatusOwner.Recording)
        {
        }

        public SystemStatus(int left, int top, int right, int bottom, SystemStatusOwner owner)
        {
            Bounds = RectHelper.FromLTRB(left, top, right, bottom);
            Owner = owner;
            SensorOk = false;
            ControllerOk = true;
            CommunicationOk = false;

            ResetValueRects();
        }

        public void ResetValueRects()
        {
            ValueRects = new Dictionary<string, Rectangle>
            {
                { "SensorStatus", RectFromModule(282, 48, 332, 71) },
                { "Communication", RectFromModule(282, 72, 332, 95) }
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
            UpdateStatus(sensorOk, communicationOk, communicationOk);
        }

        public void UpdateStatus(bool sensorOk, bool communicationOk, bool communicationConnected)
        {
            SensorOk = sensorOk;
            CommunicationOk = communicationOk;

            if (communicationConnected)
            {
                AcquireCommunication(Owner);
            }
            else
            {
                ReleaseCommunication(Owner);
            }
        }

        public void UpdateControllerStatus(bool controllerOk)
        {
            ControllerOk = controllerOk;
        }

        public static bool IsCommunicationOwnedByOther(SystemStatusOwner owner)
        {
            lock (CommunicationOwnerLock)
            {
                return _communicationOwner.HasValue && _communicationOwner.Value != owner;
            }
        }

        public static bool TryAcquireCommunication(SystemStatusOwner owner)
        {
            lock (CommunicationOwnerLock)
            {
                if (_communicationOwner.HasValue && _communicationOwner.Value != owner)
                {
                    return false;
                }

                _communicationOwner = owner;
                return true;
            }
        }

        public static void AcquireCommunication(SystemStatusOwner owner)
        {
            TryAcquireCommunication(owner);
        }

        public static void ReleaseCommunication(SystemStatusOwner owner)
        {
            lock (CommunicationOwnerLock)
            {
                if (_communicationOwner.HasValue && _communicationOwner.Value == owner)
                {
                    _communicationOwner = null;
                }
            }
        }

        public void Draw(Graphics graphics, Font baseFont)
        {
            graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            using (Font valueFont = new Font(baseFont.FontFamily, 9F, FontStyle.Regular))
            using (SolidBrush textBrush = new SolidBrush(Color.White))
            using (SolidBrush okBrush = new SolidBrush(Color.FromArgb(28, 175, 18)))
            using (SolidBrush ngBrush = new SolidBrush(Color.FromArgb(230, 38, 30)))
            {
                DrawStatus(graphics, "SensorStatus", SensorOk, valueFont, textBrush, okBrush, ngBrush);
                DrawStatus(graphics, "Communication", CommunicationOk, valueFont, textBrush, okBrush, ngBrush);
            }
        }

        private Rectangle RectFromModule(int left, int top, int right, int bottom)
        {
            return RectHelper.FromLTRB(Bounds.Left + left, Bounds.Top + top, Bounds.Left + right, Bounds.Top + bottom);
        }

        private void DrawStatus(Graphics graphics, string name, bool isOk, Font font, Brush textBrush, Brush okBrush, Brush ngBrush)
        {
            Rectangle rect = ValueRects[name];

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




