using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using JusungLevel_V2.Properties;

namespace JusungLevel_V2.Classes.Flatness
{
    public class HorizontalFlatnessGraph
    {
        private const int ChannelCount = 6;
        private const double DefaultTimeRangeSeconds = 60.0;
        private const double UpperSpecLimit = 0.6;
        private const double LowerSpecLimit = -0.6;
        private readonly List<GraphSample> _samples = new List<GraphSample>();
        private DateTime _measurementStartedAt = DateTime.MinValue;
        private readonly bool[] _channelVisible = { true, true, true, true, true, false };
        private readonly Rectangle[] _channelCheckBoxBounds = new Rectangle[ChannelCount];
        private readonly Color[] _channelColors =
        {
            Color.FromArgb(93, 154, 255),
            Color.FromArgb(255, 174, 48),
            Color.FromArgb(52, 211, 153),
            Color.FromArgb(255, 95, 130),
            Color.FromArgb(168, 128, 255),
            Color.FromArgb(34, 211, 238)
        };

        public Rectangle Bounds { get; private set; }
        public Rectangle PlotBounds { get; private set; }
        public Rectangle ShowSpecRangeCheckBoxBounds { get; private set; }
        public Rectangle AutoScaleButtonBounds { get; private set; }
        public bool ShowSpecRange { get; private set; }
        public bool AutoScale { get; set; }
        public int VisibleSensorCount { get; private set; }
        public double TimeRangeSeconds { get; private set; }

        public HorizontalFlatnessGraph(int left, int top, int right, int bottom)
        {
            Bounds = RectHelper.FromLTRB(left, top, right, bottom);
            TimeRangeSeconds = DefaultTimeRangeSeconds;
            ShowSpecRange = true;
            AutoScale = false;
            VisibleSensorCount = 4;
            ResetLayout();
            LoadDefaultSamples();
        }

        public void ResetLayout()
        {
            PlotBounds = RectFromModule(50, 72, 990, 273);

            _channelCheckBoxBounds[0] = RectFromModule(340, 9, 356, 25);
            _channelCheckBoxBounds[1] = RectFromModule(395, 9, 411, 25);
            _channelCheckBoxBounds[2] = RectFromModule(450, 9, 466, 25);
            _channelCheckBoxBounds[3] = RectFromModule(505, 9, 521, 25);
            _channelCheckBoxBounds[4] = RectFromModule(560, 9, 576, 25);
            _channelCheckBoxBounds[5] = RectFromModule(616, 9, 632, 25);
            ShowSpecRangeCheckBoxBounds = RectFromModule(690, 9, 706, 25);
            AutoScaleButtonBounds = RectFromModule(1023, 2, 1124, 32);
        }

        public void SetVisibleSensorCount(int sensorCount)
        {
            if (sensorCount < 4)
            {
                VisibleSensorCount = 4;
            }
            else if (sensorCount > 6)
            {
                VisibleSensorCount = 6;
            }
            else
            {
                VisibleSensorCount = sensorCount;
            }

            for (int i = VisibleSensorCount; i < ChannelCount; i++)
            {
                _channelVisible[i] = false;
            }
        }

        public bool HandleClick(Point location)
        {
            for (int i = 0; i < VisibleSensorCount; i++)
            {
                if (_channelCheckBoxBounds[i].Contains(location))
                {
                    _channelVisible[i] = !_channelVisible[i];
                    return true;
                }
            }

            if (ShowSpecRangeCheckBoxBounds.Contains(location))
            {
                ShowSpecRange = !ShowSpecRange;
                return true;
            }

            if (AutoScaleButtonBounds.Contains(location))
            {
                AutoScale = !AutoScale;
                return true;
            }

            return false;
        }

        public bool IsClickable(Point location)
        {
            if (ShowSpecRangeCheckBoxBounds.Contains(location)
                || AutoScaleButtonBounds.Contains(location))
            {
                return true;
            }

            for (int i = 0; i < VisibleSensorCount; i++)
            {
                if (_channelCheckBoxBounds[i].Contains(location))
                {
                    return true;
                }
            }

            return false;
        }

        public void AddSample(DateTime measuredAt, double p1, double p2, double p3, double p4, double p5, double p6)
        {
            _samples.Add(new GraphSample(measuredAt, new[] { p1, p2, p3, p4, p5, p6 }));
            TrimSamples(measuredAt);
        }

        public void ClearSamples()
        {
            _samples.Clear();
            _measurementStartedAt = DateTime.MinValue;
        }

        public void BeginMeasurement(DateTime startedAt)
        {
            _samples.Clear();
            _measurementStartedAt = startedAt;
        }

        public void Draw(Graphics graphics)
        {
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            DateTime now = _samples.Count > 0 ? _samples[_samples.Count - 1].MeasuredAt : DateTime.Now;
            double minY;
            double maxY;
            GetYAxisRange(out minY, out maxY);

            DrawAxes(graphics, minY, maxY);
            DrawSpecRange(graphics, minY, maxY);
            DrawSeries(graphics, now, minY, maxY);
            DrawSelectedCheckBoxes(graphics);
            DrawAutoScaleButton(graphics);
        }

        private void LoadDefaultSamples()
        {
            DateTime now = DateTime.Now;

            for (int i = 0; i <= 60; i++)
            {
                double t = i / 60.0;
                DateTime measuredAt = now.AddSeconds(-TimeRangeSeconds + (TimeRangeSeconds * t));
                AddSample(
                    measuredAt,
                    0.22 * Math.Sin((t * Math.PI * 6.0) - 1.0),
                    0.17 * Math.Cos((t * Math.PI * 4.0) + 0.2),
                    0.20 * Math.Sin((t * Math.PI * 5.0) + 1.6),
                    0.95 + (0.25 * Math.Cos((t * Math.PI * 3.0) - 0.7)),
                    0.12 * Math.Sin((t * Math.PI * 4.4) + 2.0),
                    0.10 * Math.Cos((t * Math.PI * 5.2) + 0.8));
            }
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
                for (int i = 0; i < VisibleSensorCount; i++)
                {
                    if (!_channelVisible[i] || double.IsNaN(sample.Values[i]))
                    {
                        continue;
                    }

                    minY = Math.Min(minY, sample.Values[i]);
                    maxY = Math.Max(maxY, sample.Values[i]);
                }
            }

            if (ShowSpecRange)
            {
                minY = Math.Min(minY, LowerSpecLimit);
                maxY = Math.Max(maxY, UpperSpecLimit);
            }

            if (minY == double.MaxValue || maxY == double.MinValue)
            {
                minY = -0.3;
                maxY = 0.3;
                return;
            }

            if (!AutoScale)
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
            using (Pen gridPen = new Pen(Color.FromArgb(70, 180, 190, 200), 1F))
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

                for (int i = 0; i <= 6; i++)
                {
                    double ratio = i / 6.0;
                    double value = maxY - ((maxY - minY) * ratio);
                    int y = PlotBounds.Top + (int)(PlotBounds.Height * ratio);

                    graphics.DrawLine(gridPen, PlotBounds.Left, y, PlotBounds.Right, y);
                    graphics.DrawString(value.ToString("0.00"), labelFont, textBrush, new Rectangle(PlotBounds.Left - 44, y - 9, 36, 18), centerFormat);
                }

                graphics.DrawString("Height(mm)", labelFont, textBrush, RectFromModule(20, 40, 120, 62));
                graphics.DrawString("Time(Sec)", labelFont, textBrush, RectFromModule(990, 270, 1085, 295));
            }
        }

        private void DrawSpecRange(Graphics graphics, double minY, double maxY)
        {
            if (!ShowSpecRange)
            {
                return;
            }

            using (Pen specPen = new Pen(Color.FromArgb(185, 225, 230, 235), 1.2F))
            using (Brush textBrush = new SolidBrush(Color.White))
            using (Font labelFont = CreateFont(9F, FontStyle.Regular))
            {
                specPen.DashStyle = DashStyle.Dot;
                DrawHorizontalGuide(graphics, specPen, textBrush, labelFont, UpperSpecLimit, "Upper Limit(0.6)", minY, maxY);
                DrawHorizontalGuide(graphics, specPen, textBrush, labelFont, 0.0, "Target(0.0)", minY, maxY);
                DrawHorizontalGuide(graphics, specPen, textBrush, labelFont, LowerSpecLimit, "Lower Limit(-0.6)", minY, maxY);
            }
        }

        private void DrawHorizontalGuide(Graphics graphics, Pen pen, Brush brush, Font font, double value, string text, double minY, double maxY)
        {
            int y = GetY(value, minY, maxY);
            graphics.DrawLine(pen, PlotBounds.Left, y, PlotBounds.Right, y);
            graphics.DrawString(text, font, brush, new Rectangle(PlotBounds.Right + 12, y - 10, 130, 20));
        }

        private void DrawSeries(Graphics graphics, DateTime now, double minY, double maxY)
        {
            using (Region previousClip = graphics.Clip.Clone())
            {
                graphics.SetClip(PlotBounds);

                for (int channel = 0; channel < VisibleSensorCount; channel++)
                {
                    if (!_channelVisible[channel])
                    {
                        continue;
                    }

                    using (Pen pen = new Pen(_channelColors[channel], 1.2F))
                    {
                        pen.DashStyle = DashStyle.Dot;
                        Point? previous = null;

                        foreach (GraphSample sample in _samples)
                        {
                            if (double.IsNaN(sample.Values[channel]))
                            {
                                previous = null;
                                continue;
                            }

                            int x;
                            if (!TryGetX(sample.MeasuredAt, now, out x))
                            {
                                previous = null;
                                continue;
                            }

                            int y = GetY(sample.Values[channel], minY, maxY);
                            Point current = new Point(x, y);

                            if (previous.HasValue)
                            {
                                graphics.DrawLine(pen, previous.Value, current);
                            }

                            previous = current;
                        }
                    }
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

        private void DrawSelectedCheckBoxes(Graphics graphics)
        {
            for (int i = 0; i < VisibleSensorCount; i++)
            {
                if (_channelVisible[i])
                {
                    graphics.DrawImage(GetCheckBoxImage(i), _channelCheckBoxBounds[i]);
                }
            }

            if (ShowSpecRange)
            {
                graphics.DrawImage(Resources.checkbox_on_ShowSpecRange, ShowSpecRangeCheckBoxBounds);
            }
        }

        private void DrawAutoScaleButton(Graphics graphics)
        {
            if (AutoScale)
            {
                graphics.DrawImage(Resources.AutoScale_on, AutoScaleButtonBounds);
            }
        }

        private Image GetCheckBoxImage(int channelIndex)
        {
            switch (channelIndex)
            {
                case 0:
                    return Resources.checkbox_on_p1;
                case 1:
                    return Resources.checkbox_on_p2;
                case 2:
                    return Resources.checkbox_on_p3;
                case 3:
                    return Resources.checkbox_on_p4;
                case 4:
                    return Resources.checkbox_on_p5;
                case 5:
                    return Resources.checkbox_on_p6;
                default:
                    return null;
            }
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
            public GraphSample(DateTime measuredAt, double[] values)
            {
                MeasuredAt = measuredAt;
                Values = values;
            }

            public DateTime MeasuredAt { get; private set; }
            public double[] Values { get; private set; }
        }
    }
}
