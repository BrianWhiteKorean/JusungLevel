using System.Drawing;

namespace JusungLevel.Classes
{
    public class Measurement
    {
        public Rectangle Bounds { get; set; }
        public Rectangle StartButtonBounds { get; private set; }
        public Rectangle StopButtonBounds { get; private set; }
        public bool IsReceiving { get; private set; }

        public Measurement(int left, int top, int right, int bottom)
        {
            Bounds = RectHelper.FromLTRB(left, top, right, bottom);
            ResetLayout();
        }

        public void ResetLayout()
        {
            StartButtonBounds = RectFromModule(10, 45, 122, 142);
            StopButtonBounds = RectFromModule(132, 45, 244, 142);
        }

        public bool HandleClick(Point location)
        {
            if (StartButtonBounds.Contains(location))
            {
                Start();
                return true;
            }

            if (StopButtonBounds.Contains(location))
            {
                Stop();
                return true;
            }

            return false;
        }

        public void Start()
        {
            IsReceiving = true;
        }

        public void Stop()
        {
            IsReceiving = false;
        }

        private Rectangle RectFromModule(int left, int top, int right, int bottom)
        {
            return RectHelper.FromLTRB(Bounds.Left + left, Bounds.Top + top, Bounds.Left + right, Bounds.Top + bottom);
        }
    }
}
