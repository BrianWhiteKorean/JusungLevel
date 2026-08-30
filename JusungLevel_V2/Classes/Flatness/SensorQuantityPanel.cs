using System.Drawing;
using JusungLevel_V2.Properties;

namespace JusungLevel_V2.Classes.Flatness
{
    public class SensorQuantityPanel
    {
        private readonly Rectangle _sensor4ButtonBounds;
        private readonly Rectangle _sensor5ButtonBounds;
        private readonly Rectangle _sensor6ButtonBounds;
        private bool _isKorean = true;

        public Rectangle Bounds { get; private set; }
        public int SensorCount { get; private set; }

        public SensorQuantityPanel(int left, int top)
        {
            Bounds = new Rectangle(left, top, 265, 379);
            SensorCount = 4;

            _sensor4ButtonBounds = RectFromPanel(10, 43, 89, 84);
            _sensor5ButtonBounds = RectFromPanel(99, 43, 174, 84);
            _sensor6ButtonBounds = RectFromPanel(184, 43, 260, 84);
        }

        public void SetKorean(bool isKorean)
        {
            _isKorean = isKorean;
        }

        public bool HandleClick(Point location)
        {
            if (_sensor4ButtonBounds.Contains(location))
            {
                SensorCount = 4;
                return true;
            }

            if (_sensor5ButtonBounds.Contains(location))
            {
                SensorCount = 5;
                return true;
            }

            if (_sensor6ButtonBounds.Contains(location))
            {
                SensorCount = 6;
                return true;
            }

            return false;
        }

        public bool IsClickable(Point location)
        {
            return _sensor4ButtonBounds.Contains(location)
                || _sensor5ButtonBounds.Contains(location)
                || _sensor6ButtonBounds.Contains(location);
        }

        public void Draw(Graphics graphics)
        {
            graphics.DrawImage(GetImage(), Bounds);
        }

        private Image GetImage()
        {
            if (_isKorean)
            {
                switch (SensorCount)
                {
                    case 5:
                        return Resources.Sensor5_kr;
                    case 6:
                        return Resources.Sensor6_kr;
                    default:
                        return Resources.Sensor4_kr;
                }
            }

            switch (SensorCount)
            {
                case 5:
                    return Resources.Sensor5_en;
                case 6:
                    return Resources.Sensor6_en;
                default:
                    return Resources.Sensor4_en;
            }
        }

        private Rectangle RectFromPanel(int left, int top, int right, int bottom)
        {
            return new Rectangle(Bounds.Left + left, Bounds.Top + top, right - left, bottom - top);
        }
    }
}
