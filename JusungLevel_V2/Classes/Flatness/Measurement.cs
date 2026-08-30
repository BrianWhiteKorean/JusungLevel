using System.Drawing;
using JusungLevel_V2.Properties;

namespace JusungLevel_V2.Classes.Flatness
{
    public class Measurement
    {
        private readonly int[] _intervalOptions = { 1000, 800, 600, 400, 200, 100 };

        public Rectangle Bounds { get; private set; }
        public Rectangle StartButtonBounds { get; private set; }
        public Rectangle StopButtonBounds { get; private set; }
        public Rectangle SpeedComboBounds { get; private set; }
        public Rectangle SpeedComboDropDownBounds { get; private set; }
        public bool IsMeasuring { get; private set; }
        public bool IsSpeedComboOpen { get; private set; }
        public int SelectedIntervalMilliseconds { get; private set; }
        public FlatnessMeasurementAction LastAction { get; private set; }

        public Measurement(int left, int top, int right, int bottom)
        {
            Bounds = RectHelper.FromLTRB(left, top, right, bottom);
            SelectedIntervalMilliseconds = 1000;
            ResetLayout();
        }

        public void ResetLayout()
        {
            StartButtonBounds = RectFromModule(10, 44, 115, 114);
            StopButtonBounds = RectFromModule(125, 44, 230, 114);
            SpeedComboBounds = RectFromModule(10, 145, 230, 176);
            SpeedComboDropDownBounds = new Rectangle(
                SpeedComboBounds.Left - 13,
                SpeedComboBounds.Top - 4,
                Resources.FlatMeasureCombo.Width,
                Resources.FlatMeasureCombo.Height);
        }

        public bool HandleClick(Point location)
        {
            LastAction = FlatnessMeasurementAction.None;

            if (IsSpeedComboOpen)
            {
                if (HandleSpeedComboDropDownClick(location))
                {
                    return true;
                }

                IsSpeedComboOpen = false;
                LastAction = FlatnessMeasurementAction.SpeedChanged;
                return SpeedComboDropDownBounds.Contains(location);
            }

            if (StartButtonBounds.Contains(location))
            {
                Start();
                LastAction = FlatnessMeasurementAction.Start;
                return true;
            }

            if (StopButtonBounds.Contains(location))
            {
                Stop();
                LastAction = FlatnessMeasurementAction.Stop;
                return true;
            }

            if (SpeedComboBounds.Contains(location))
            {
                IsSpeedComboOpen = true;
                LastAction = FlatnessMeasurementAction.SpeedComboOpened;
                return true;
            }

            return false;
        }

        public bool IsClickable(Point location)
        {
            return StartButtonBounds.Contains(location)
                || StopButtonBounds.Contains(location)
                || SpeedComboBounds.Contains(location)
                || (IsSpeedComboOpen && SpeedComboDropDownBounds.Contains(location));
        }

        public void Draw(Graphics graphics, Font baseFont)
        {
            DrawSelectedSpeed(graphics, baseFont);

            if (IsSpeedComboOpen)
            {
                graphics.DrawImage(Resources.FlatMeasureCombo, SpeedComboDropDownBounds);
                DrawSpeedComboItems(graphics, baseFont);
            }
        }

        public void Start()
        {
            IsMeasuring = true;
        }

        public void Stop()
        {
            IsMeasuring = false;
        }

        private Rectangle RectFromModule(int left, int top, int right, int bottom)
        {
            return RectHelper.FromLTRB(Bounds.Left + left, Bounds.Top + top, Bounds.Left + right, Bounds.Top + bottom);
        }

        private bool HandleSpeedComboDropDownClick(Point location)
        {
            if (!SpeedComboDropDownBounds.Contains(location))
            {
                IsSpeedComboOpen = false;
                LastAction = FlatnessMeasurementAction.SpeedChanged;
                return false;
            }

            int itemTop = SpeedComboDropDownBounds.Top + 36;
            const int itemHeight = 18;

            for (int i = 0; i < _intervalOptions.Length; i++)
            {
                Rectangle itemBounds = new Rectangle(
                    SpeedComboDropDownBounds.Left,
                    itemTop + (i * itemHeight),
                    SpeedComboDropDownBounds.Width,
                    itemHeight);

                if (itemBounds.Contains(location))
                {
                    SelectedIntervalMilliseconds = _intervalOptions[i];
                    IsSpeedComboOpen = false;
                    LastAction = FlatnessMeasurementAction.SpeedChanged;
                    return true;
                }
            }

            IsSpeedComboOpen = false;
            LastAction = FlatnessMeasurementAction.SpeedChanged;
            return true;
        }

        private void DrawSelectedSpeed(Graphics graphics, Font baseFont)
        {
            Rectangle textBounds = Rectangle.Inflate(SpeedComboBounds, -10, -1);
            DrawSpeedText(graphics, baseFont, SelectedIntervalMilliseconds + " ms", textBounds);
        }

        private void DrawSpeedComboItems(Graphics graphics, Font baseFont)
        {
            Rectangle selectedTextBounds = new Rectangle(
                SpeedComboBounds.Left,
                SpeedComboBounds.Top,
                SpeedComboBounds.Width,
                SpeedComboBounds.Height);
            DrawSpeedText(graphics, baseFont, SelectedIntervalMilliseconds + " ms", Rectangle.Inflate(selectedTextBounds, -10, -1));

            int itemTop = SpeedComboDropDownBounds.Top + 36;
            const int itemHeight = 18;

            for (int i = 0; i < _intervalOptions.Length; i++)
            {
                Rectangle itemBounds = new Rectangle(
                    SpeedComboDropDownBounds.Left + 24,
                    itemTop + (i * itemHeight),
                    SpeedComboDropDownBounds.Width - 34,
                    itemHeight);

                DrawSpeedText(graphics, baseFont, _intervalOptions[i] + " ms", itemBounds);
            }
        }

        private void DrawSpeedText(Graphics graphics, Font baseFont, string text, Rectangle bounds)
        {
            using (Brush brush = new SolidBrush(Color.White))
            using (Font font = new Font(baseFont.FontFamily, 9F, FontStyle.Regular))
            using (StringFormat format = new StringFormat())
            {
                format.Alignment = StringAlignment.Near;
                format.LineAlignment = StringAlignment.Center;
                format.Trimming = StringTrimming.EllipsisCharacter;
                format.FormatFlags = StringFormatFlags.NoWrap;

                graphics.DrawString(text, font, brush, bounds, format);
            }
        }
    }

    public enum FlatnessMeasurementAction
    {
        None,
        Start,
        Stop,
        SpeedComboOpened,
        SpeedChanged
    }
}
