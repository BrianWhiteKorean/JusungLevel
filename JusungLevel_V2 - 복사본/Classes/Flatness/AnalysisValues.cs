using System;
using System.Drawing;

namespace JusungLevel_V2.Classes.Flatness
{
    public class AnalysisValues
    {
        private const int SensorCount = 6;
        private readonly double[] _minValues = new double[SensorCount];
        private readonly double[] _maxValues = new double[SensorCount];

        public Rectangle Bounds { get; private set; }
        public int DataCount { get; private set; }

        public AnalysisValues(int left, int top, int right, int bottom)
        {
            Bounds = RectHelper.FromLTRB(left, top, right, bottom);
            LoadDefaultValues();
        }

        public void UpdateValues(double[] minValues, double[] maxValues, int dataCount)
        {
            if (minValues == null)
            {
                throw new ArgumentNullException("minValues");
            }

            if (maxValues == null)
            {
                throw new ArgumentNullException("maxValues");
            }

            for (int i = 0; i < SensorCount; i++)
            {
                _minValues[i] = i < minValues.Length ? minValues[i] : double.NaN;
                _maxValues[i] = i < maxValues.Length ? maxValues[i] : double.NaN;
            }

            DataCount = Math.Max(0, dataCount);
        }

        public void UpdateSensorValue(int sensorIndex, double minValue, double maxValue)
        {
            if (sensorIndex < 1 || sensorIndex > SensorCount)
            {
                throw new ArgumentOutOfRangeException("sensorIndex");
            }

            _minValues[sensorIndex - 1] = minValue;
            _maxValues[sensorIndex - 1] = maxValue;
        }

        public void UpdateDataCount(int dataCount)
        {
            DataCount = Math.Max(0, dataCount);
        }

        public void Clear()
        {
            for (int i = 0; i < SensorCount; i++)
            {
                _minValues[i] = double.NaN;
                _maxValues[i] = double.NaN;
            }

            DataCount = 0;
        }

        public void Draw(Graphics graphics)
        {
            graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            using (Font rowFont = CreateFont(9F, FontStyle.Regular))
            using (Brush textBrush = new SolidBrush(Color.White))
            {
                for (int i = 0; i < SensorCount; i++)
                {
                    DrawSensorRow(graphics, i, rowFont, textBrush);
                }

                DrawText(graphics, DataCount.ToString(), rowFont, textBrush, RectFromModule(102, 235, 358, 262), StringAlignment.Center);
            }
        }

        private void LoadDefaultValues()
        {
            UpdateValues(
                new[] { 0.088, 0.098, 0.096, 0.111, 0.121, double.NaN },
                new[] { 0.300, 0.299, 0.289, 0.300, 0.303, double.NaN },
                600);
        }

        private void DrawSensorRow(Graphics graphics, int sensorIndex, Font font, Brush brush)
        {
            int rowTop = 70 + (sensorIndex * 27);
            int rowBottom = rowTop + 27;

            DrawText(graphics, "P" + (sensorIndex + 1), font, brush, RectFromModule(0, rowTop, 102, rowBottom), StringAlignment.Center);
            DrawText(graphics, FormatValue(_minValues[sensorIndex]), font, brush, RectFromModule(110, rowTop, 218, rowBottom), StringAlignment.Far);
            DrawText(graphics, FormatValue(_maxValues[sensorIndex]), font, brush, RectFromModule(240, rowTop, 348, rowBottom), StringAlignment.Far);
        }

        private string FormatValue(double value)
        {
            if (double.IsNaN(value))
            {
                return "N/A";
            }

            return value.ToString("0.000") + "mm";
        }

        private void DrawText(Graphics graphics, string text, Font font, Brush brush, Rectangle rect, StringAlignment alignment)
        {
            using (StringFormat format = new StringFormat())
            {
                format.Alignment = alignment;
                format.LineAlignment = StringAlignment.Center;
                format.Trimming = StringTrimming.EllipsisCharacter;
                format.FormatFlags = StringFormatFlags.NoWrap;

                graphics.DrawString(text, font, brush, rect, format);
            }
        }

        private Font CreateFont(float size, FontStyle style)
        {
            return new Font("Pretandard", size, style, GraphicsUnit.Point, 129);
        }

        private Rectangle RectFromModule(int left, int top, int right, int bottom)
        {
            return RectHelper.FromLTRB(Bounds.Left + left, Bounds.Top + top, Bounds.Left + right, Bounds.Top + bottom);
        }
    }
}
