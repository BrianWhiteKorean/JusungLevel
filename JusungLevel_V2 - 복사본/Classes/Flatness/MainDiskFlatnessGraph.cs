using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace JusungLevel_V2.Classes.Flatness
{
    public class MainDiskFlatnessGraph
    {
        private const double TimeRangeSeconds = 30.0;
        private readonly List<GraphSample> _samples = new List<GraphSample>();
        private DateTime _measurementStartedAt = DateTime.MinValue;

        public Rectangle Bounds { get; private set; }
        public Rectangle PlotBounds { get; private set; }

        public MainDiskFlatnessGraph(int left, int top, int right, int bottom)
        {
            Bounds = RectHelper.FromLTRB(left, top, right, bottom);
            PlotBounds = RectFromModule(66, 50, 676, 224);
        }

        public void BeginMeasurement(DateTime startedAt)
        {
            _samples.Clear();
            _measurementStartedAt = startedAt;
        }

        public void ClearSamples()
        {
            _samples.Clear();
            _measurementStartedAt = DateTime.MinValue;
        }

        public void AddSample(DateTime measuredAt, double p1)
        {
            if (double.IsNaN(p1))
            {
                return;
            }

            _samples.Add(new GraphSample(measuredAt, p1));
            TrimSamples(measuredAt);
        }

        public void Draw(Graphics graphics)
        {
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            double minY;
            double maxY;
            GetYAxisRange(out minY, out maxY);

            DrawAxes(graphics, minY, maxY);
            DrawSeries(graphics, minY, maxY);
        }

        private void TrimSamples(DateTime now)
        {
            DateTime limit = now.AddSeconds(-TimeRangeSeconds);
            _samples.RemoveAll(sample => sample.MeasuredAt < limit);
        }

        private void GetYAxisRange(out double minY, out double maxY)
        {
            minY = double.MaxValue;
            maxY = double.MinValue;

            foreach (GraphSample sample in _samples)
            {
                minY = Math.Min(minY, sample.Value);
                maxY = Math.Max(maxY, sample.Value);
            }

            if (minY == double.MaxValue || maxY == double.MinValue)
            {
                minY = -0.6;
                maxY = 0.6;
                return;
            }

            if (Math.Abs(maxY - minY) < 0.001)
            {
                minY -= 0.1;
                maxY += 0.1;
                return;
            }

            double padding = Math.Max((maxY - minY) * 0.15, 0.05);
            minY -= padding;
            maxY += padding;
        }

        private void DrawAxes(Graphics graphics, double minY, double maxY)
        {
            using (Pen axisPen = new Pen(Color.FromArgb(130, 180, 190, 200), 1F))
            using (Pen gridPen = new Pen(Color.FromArgb(55, 180, 190, 200), 1F))
            using (Brush textBrush = new SolidBrush(Color.White))
            using (Font labelFont = CreateFont(9F, FontStyle.Regular))
            using (StringFormat centerFormat = new StringFormat())
            {
                centerFormat.Alignment = StringAlignment.Center;
                centerFormat.LineAlignment = StringAlignment.Center;
                gridPen.DashStyle = DashStyle.Dot;

                graphics.DrawLine(axisPen, PlotBounds.Left, PlotBounds.Bottom, PlotBounds.Right, PlotBounds.Bottom);
                graphics.DrawLine(axisPen, PlotBounds.Left, PlotBounds.Top, PlotBounds.Left, PlotBounds.Bottom);

                for (int i = 0; i <= 6; i++)
                {
                    double ratio = i / 6.0;
                    int x = PlotBounds.Left + (int)(PlotBounds.Width * ratio);
                    double seconds = TimeRangeSeconds * ratio;

                    graphics.DrawLine(gridPen, x, PlotBounds.Top, x, PlotBounds.Bottom);
                    graphics.DrawString(seconds.ToString("0"), labelFont, textBrush, new Rectangle(x - 20, PlotBounds.Bottom + 6, 40, 18), centerFormat);
                }

                for (int i = 0; i <= 4; i++)
                {
                    double ratio = i / 4.0;
                    double value = maxY - ((maxY - minY) * ratio);
                    int y = PlotBounds.Top + (int)(PlotBounds.Height * ratio);

                    graphics.DrawLine(gridPen, PlotBounds.Left, y, PlotBounds.Right, y);
                    graphics.DrawString(value.ToString("0.00"), labelFont, textBrush, new Rectangle(PlotBounds.Left - 44, y - 9, 36, 18), centerFormat);
                }
            }
        }

        private void DrawSeries(Graphics graphics, double minY, double maxY)
        {
            if (_samples.Count <= 0)
            {
                return;
            }

            DateTime now = _samples[_samples.Count - 1].MeasuredAt;

            using (Region previousClip = graphics.Clip.Clone())
            using (Pen pen = new Pen(Color.FromArgb(93, 154, 255), 1.4F))
            {
                graphics.SetClip(PlotBounds);
                pen.DashStyle = DashStyle.Dot;
                Point? previous = null;

                foreach (GraphSample sample in _samples)
                {
                    int x;
                    if (!TryGetX(sample.MeasuredAt, now, out x))
                    {
                        previous = null;
                        continue;
                    }

                    int y = GetY(sample.Value, minY, maxY);
                    Point current = new Point(x, y);

                    if (previous.HasValue)
                    {
                        graphics.DrawLine(pen, previous.Value, current);
                    }

                    previous = current;
                }

                graphics.Clip = previousClip;
            }
        }

        private bool TryGetX(DateTime measuredAt, DateTime now, out int x)
        {
            x = 0;

            if (_measurementStartedAt != DateTime.MinValue)
            {
                double elapsedSeconds = (measuredAt - _measurementStartedAt).TotalSeconds;
                double currentElapsedSeconds = (now - _measurementStartedAt).TotalSeconds;
                if (elapsedSeconds < 0)
                {
                    return false;
                }

                if (currentElapsedSeconds <= TimeRangeSeconds)
                {
                    if (elapsedSeconds > TimeRangeSeconds)
                    {
                        return false;
                    }

                    x = PlotBounds.Left + (int)((elapsedSeconds / TimeRangeSeconds) * PlotBounds.Width);
                    return true;
                }
            }

            double ageSeconds = (now - measuredAt).TotalSeconds;
            if (ageSeconds < 0 || ageSeconds > TimeRangeSeconds)
            {
                return false;
            }

            x = PlotBounds.Right - (int)((ageSeconds / TimeRangeSeconds) * PlotBounds.Width);
            return true;
        }

        private int GetY(double value, double minY, double maxY)
        {
            double ratio = (maxY - value) / (maxY - minY);
            return PlotBounds.Top + (int)(PlotBounds.Height * ratio);
        }

        private Font CreateFont(float size, FontStyle style)
        {
            return new Font("Pretandard", size, style, GraphicsUnit.Point, 129);
        }

        private Rectangle RectFromModule(int left, int top, int right, int bottom)
        {
            return RectHelper.FromLTRB(Bounds.Left + left, Bounds.Top + top, Bounds.Left + right, Bounds.Top + bottom);
        }

        private class GraphSample
        {
            public GraphSample(DateTime measuredAt, double value)
            {
                MeasuredAt = measuredAt;
                Value = value;
            }

            public DateTime MeasuredAt { get; private set; }
            public double Value { get; private set; }
        }
    }
}
