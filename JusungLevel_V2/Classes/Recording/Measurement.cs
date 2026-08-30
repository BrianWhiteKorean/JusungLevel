using System.Drawing;

namespace JusungLevel_V2.Classes.Recording
{
    public class Measurement
    {
        public Rectangle Bounds { get; set; }
        public Rectangle StartButtonBounds { get; private set; }
        public Rectangle StopButtonBounds { get; private set; }
        public Rectangle ResetButtonBounds { get; private set; }
        public bool IsReceiving { get; private set; }
        public MeasurementAction LastAction { get; private set; }

        public Measurement(int left, int top, int right, int bottom)
        {
            Bounds = RectHelper.FromLTRB(left, top, right, bottom);
            ResetLayout();
        }

        public void ResetLayout()
        {
            StartButtonBounds = RectFromModule(10, 45, 123, 136);
            StopButtonBounds = RectFromModule(133, 45, 246, 136);
            ResetButtonBounds = RectFromModule(10, 146, 246, 186);
        }

        public bool HandleClick(Point location)
        {
            LastAction = MeasurementAction.None;

            if (StartButtonBounds.Contains(location))
            {
                Start();
                LastAction = MeasurementAction.Start;
                return true;
            }

            if (StopButtonBounds.Contains(location))
            {
                Stop();
                LastAction = MeasurementAction.Stop;
                return true;
            }

            if (ResetButtonBounds.Contains(location))
            {
                LastAction = MeasurementAction.Reset;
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

    public enum MeasurementAction
    {
        None,
        Start,
        Stop,
        Reset
    }
}




