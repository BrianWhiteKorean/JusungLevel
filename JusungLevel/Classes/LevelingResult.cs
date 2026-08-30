using System;
using System.Collections.Generic;
using System.Drawing;

namespace JusungLevel.Classes
{
    public class LevelingResult
    {
        private const int RequiredSampleCount = 10;
        private const double DefaultHeightTolerance = 0.20;
        private const double MaxFlatness = 0.20;
        private const double MaxTilt = 0.10;
        private readonly List<SensorSample> _samples = new List<SensorSample>();

        public Rectangle Bounds { get; set; }
        public Dictionary<string, PointData> Points { get; private set; }
        public Dictionary<string, Rectangle> ValueRects { get; private set; }
        public double HeightAvg { get; private set; }
        public double Flatness { get; private set; }
        public double TiltX { get; private set; }
        public double TiltY { get; private set; }
        public string Result { get; private set; }
        public bool HasResult { get; private set; }
        public double LastAverageP1 { get; private set; }
        public double LastAverageP2 { get; private set; }
        public double LastAverageP3 { get; private set; }
        public double LastAverageP4 { get; private set; }
        public double TargetHeight { get; private set; }
        public double HeightTolerance { get; private set; }

        public LevelingResult(int left, int top, int right, int bottom)
        {
            Bounds = RectHelper.FromLTRB(left, top, right, bottom);
            Result = string.Empty;
            TargetHeight = 5.00;
            HeightTolerance = DefaultHeightTolerance;

            Points = new Dictionary<string, PointData>
            {
                { "HeightAvg", new PointData("HeightAvg", HeightAvg) },
                { "Flatness", new PointData("Flatness", Flatness) },
                { "TiltX", new PointData("TiltX", TiltX) },
                { "TiltY", new PointData("TiltY", TiltY) }
            };

            ResetValueRects();
        }

        public void ResetValueRects()
        {
            ValueRects = new Dictionary<string, Rectangle>
            {
                { "HeightAvg", RectFromModule(90, 118, 190, 160) },
                { "Flatness", RectFromModule(285, 118, 385, 160) },
                { "TiltX", RectFromModule(482, 118, 582, 160) },
                { "TiltY", RectFromModule(680, 118, 780, 160) },
                { "Result", RectFromModule(830, 112, 965, 165) }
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

        public void SetValueRects(Dictionary<string, Rectangle> valueRects)
        {
            foreach (var valueRect in valueRects)
            {
                SetValueRect(valueRect.Key, valueRect.Value);
            }
        }

        public void UpdateValue(string name, double newValue)
        {
            if (Points.ContainsKey(name))
            {
                Points[name].Value = newValue;
            }

            if (name == "HeightAvg")
            {
                HeightAvg = newValue;
            }
            else if (name == "Flatness")
            {
                Flatness = newValue;
            }
            else if (name == "TiltX")
            {
                TiltX = newValue;
            }
            else if (name == "TiltY")
            {
                TiltY = newValue;
            }
        }

        public void UpdateValues(double heightAvg, double flatness, double tiltX, double tiltY, string result)
        {
            UpdateValue("HeightAvg", heightAvg);
            UpdateValue("Flatness", flatness);
            UpdateValue("TiltX", tiltX);
            UpdateValue("TiltY", tiltY);
            UpdateResult(result);
            HasResult = true;
        }

        public void UpdateReference(double targetHeight, double heightTolerance)
        {
            TargetHeight = targetHeight;
            HeightTolerance = heightTolerance;
        }

        public void CalculateFromSensors(double p1, double p2, double p3, double p4)
        {
            LastAverageP1 = p1;
            LastAverageP2 = p2;
            LastAverageP3 = p3;
            LastAverageP4 = p4;

            double average = (p1 + p2 + p3 + p4) / 4.0;
            double min = Math.Min(Math.Min(p1, p2), Math.Min(p3, p4));
            double max = Math.Max(Math.Max(p1, p2), Math.Max(p3, p4));
            double flatness = max - min;
            double tiltX = ((p1 + p2) - (p3 + p4)) / 2.0;
            double tiltY = ((p1 + p4) - (p2 + p3)) / 2.0;
            string result = IsOk(average, flatness, tiltX, tiltY) ? "OK" : "NG";

            UpdateValues(average, flatness, tiltX, tiltY, result);
        }

        public bool AddSample(double p1, double p2, double p3, double p4)
        {
            _samples.Add(new SensorSample(p1, p2, p3, p4));

            if (_samples.Count < RequiredSampleCount)
            {
                return false;
            }

            double averageP1 = 0.0;
            double averageP2 = 0.0;
            double averageP3 = 0.0;
            double averageP4 = 0.0;

            foreach (SensorSample sample in _samples)
            {
                averageP1 += sample.P1;
                averageP2 += sample.P2;
                averageP3 += sample.P3;
                averageP4 += sample.P4;
            }

            averageP1 /= _samples.Count;
            averageP2 /= _samples.Count;
            averageP3 /= _samples.Count;
            averageP4 /= _samples.Count;

            _samples.Clear();

            CalculateFromSensors(averageP1, averageP2, averageP3, averageP4);
            return true;
        }

        public void ResetMeasurementData(bool clearResult)
        {
            _samples.Clear();

            if (!clearResult)
            {
                return;
            }

            HeightAvg = 0.0;
            Flatness = 0.0;
            TiltX = 0.0;
            TiltY = 0.0;
            LastAverageP1 = 0.0;
            LastAverageP2 = 0.0;
            LastAverageP3 = 0.0;
            LastAverageP4 = 0.0;
            Result = string.Empty;
            HasResult = false;

            UpdatePoint("HeightAvg", HeightAvg);
            UpdatePoint("Flatness", Flatness);
            UpdatePoint("TiltX", TiltX);
            UpdatePoint("TiltY", TiltY);
        }

        private bool IsOk(double average, double flatness, double tiltX, double tiltY)
        {
            return TargetHeight - HeightTolerance <= average
                && average <= TargetHeight + HeightTolerance
                && flatness <= MaxFlatness
                && Math.Abs(tiltX) <= MaxTilt
                && Math.Abs(tiltY) <= MaxTilt;
        }

        public void UpdateResult(string result)
        {
            Result = result;
        }

        public LevelingHistoryEntry CreateHistoryEntry(int no, string note)
        {
            return new LevelingHistoryEntry(no, DateTime.Now, LastAverageP1, LastAverageP2, LastAverageP3, LastAverageP4, HeightAvg, Flatness, TiltX, TiltY, Result, note);
        }

        public void Draw(Graphics graphics, Font baseFont)
        {
            ClearValueAreas(graphics);

            if (!HasResult)
            {
                return;
            }

            graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            using (SolidBrush valueBrush = new SolidBrush(Color.FromArgb(95, 215, 35)))
            using (SolidBrush ngBrush = new SolidBrush(Color.FromArgb(255, 45, 30)))
            using (Font valueFont = new Font(baseFont.FontFamily, 18F, FontStyle.Bold))
            //using (Font unitFont = new Font(baseFont.FontFamily, 9F, FontStyle.Bold))
            using (Font resultFont = new Font(baseFont.FontFamily, 22F, FontStyle.Bold))
            {
                //DrawValueWithUnit(graphics, "HeightAvg", Points["HeightAvg"].Value.ToString("0.00"), "mm", valueFont, unitFont, valueBrush);
                //DrawValueWithUnit(graphics, "Flatness", Points["Flatness"].Value.ToString("0.00"), "mm", valueFont, unitFont, valueBrush);
                //DrawValueWithUnit(graphics, "TiltX", Points["TiltX"].Value.ToString("0.00"), "mm", valueFont, unitFont, valueBrush);
                //DrawValueWithUnit(graphics, "TiltY", Points["TiltY"].Value.ToString("0.00"), "mm", valueFont, unitFont, valueBrush);
                DrawValueWithoutUnit(graphics, "HeightAvg", HeightAvg.ToString("0.00"), valueFont, valueBrush);
                DrawValueWithoutUnit(graphics, "Flatness", Flatness.ToString("0.00"), valueFont, valueBrush);
                DrawValueWithoutUnit(graphics, "TiltX", TiltX.ToString("0.00"), valueFont, valueBrush);
                DrawValueWithoutUnit(graphics, "TiltY", TiltY.ToString("0.00"), valueFont, valueBrush);
                DrawText(graphics, "Result", Result, resultFont, Result == "OK" ? valueBrush : ngBrush, StringAlignment.Center);
            }
        }

        private void ClearValueAreas(Graphics graphics)
        {
            using (SolidBrush backgroundBrush = new SolidBrush(Color.FromArgb(14, 24, 42)))
            {
                foreach (Rectangle rect in ValueRects.Values)
                {
                    graphics.FillRectangle(backgroundBrush, rect);
                }
            }
        }

        private Rectangle RectFromModule(int left, int top, int right, int bottom)
        {
            return RectHelper.FromLTRB(Bounds.Left + left, Bounds.Top + top, Bounds.Left + right, Bounds.Top + bottom);
        }

        private void DrawValueWithUnit(Graphics graphics, string name, string value, string unit, Font valueFont, Font unitFont, Brush brush)
        {
            Rectangle rect = ValueRects[name];
            SizeF valueSize = graphics.MeasureString(value, valueFont);

            Rectangle valueRect = new Rectangle(rect.Left, rect.Top, (int)valueSize.Width + 4, rect.Height);
            Rectangle unitRect = new Rectangle(valueRect.Right - 2, rect.Top + 8, rect.Right - valueRect.Right + 2, rect.Height - 8);

            using (SolidBrush backgroundBrush = new SolidBrush(Color.FromArgb(14, 24, 42)))
            {
                graphics.FillRectangle(backgroundBrush, rect);
            }

            DrawText(graphics, value, valueFont, brush, valueRect, StringAlignment.Near);
            DrawText(graphics, unit, unitFont, brush, unitRect, StringAlignment.Near);
        }

        private void DrawValueWithoutUnit(Graphics graphics, string name, string value, Font valueFont, Brush brush)
        {
            Rectangle rect = ValueRects[name];
            SizeF valueSize = graphics.MeasureString(value, valueFont);

            Rectangle valueRect = new Rectangle(rect.Left, rect.Top, (int)valueSize.Width + 4, rect.Height);
            Rectangle unitRect = new Rectangle(valueRect.Right - 2, rect.Top + 8, rect.Right - valueRect.Right + 2, rect.Height - 8);

            using (SolidBrush backgroundBrush = new SolidBrush(Color.FromArgb(14, 24, 42)))
            {
                graphics.FillRectangle(backgroundBrush, rect);
            }

            DrawText(graphics, value, valueFont, brush, valueRect, StringAlignment.Near);
        }

        private void UpdatePoint(string name, double value)
        {
            if (Points.ContainsKey(name))
            {
                Points[name].Value = value;
            }
        }

        private void DrawText(Graphics graphics, string name, string text, Font font, Brush brush, StringAlignment alignment)
        {
            DrawText(graphics, text, font, brush, ValueRects[name], alignment);
        }

        private void DrawText(Graphics graphics, string text, Font font, Brush brush, Rectangle rect, StringAlignment alignment)
        {
            using (StringFormat format = new StringFormat())
            {
                format.Alignment = alignment;
                format.LineAlignment = StringAlignment.Center;
                format.Trimming = StringTrimming.EllipsisCharacter;

                graphics.DrawString(text, font, brush, rect, format);
            }
        }

        private class SensorSample
        {
            public double P1 { get; private set; }
            public double P2 { get; private set; }
            public double P3 { get; private set; }
            public double P4 { get; private set; }

            public SensorSample(double p1, double p2, double p3, double p4)
            {
                P1 = p1;
                P2 = p2;
                P3 = p3;
                P4 = p4;
            }
        }
    }
}
