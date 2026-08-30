using System.Collections.Generic;
using System.Drawing;

namespace JusungLevel_V2.Classes.Flatness
{
    public class SensorInputValues
    {
        private readonly Color[] _valueColors =
        {
            Color.FromArgb(93, 154, 255),
            Color.FromArgb(255, 174, 48),
            Color.FromArgb(52, 211, 153),
            Color.FromArgb(255, 95, 130),
            Color.FromArgb(168, 128, 255),
            Color.FromArgb(34, 211, 238)
        };

        public Rectangle Bounds { get; private set; }
        public Dictionary<string, Rectangle> ValueRects { get; private set; }
        public double[] Values { get; private set; }
        public int VisibleSensorCount { get; private set; }

        public SensorInputValues(int left, int top, int right, int bottom)
        {
            Bounds = RectHelper.FromLTRB(left, top, right, bottom);
            Values = new[] { 4.92, 5.08, 4.95, 5.13, 5.01, 4.99 };
            VisibleSensorCount = 4;
            ResetValueRects();
        }

        public void ResetValueRects()
        {
            ValueRects = new Dictionary<string, Rectangle>
            {
                { "P1", RectFromModule(25, 128, 103, 170) },
                { "P2", RectFromModule(133, 128, 211, 170) },
                { "P3", RectFromModule(241, 128, 319, 170) },
                { "P4", RectFromModule(349, 128, 427, 170) },
                { "P5", RectFromModule(457, 128, 535, 170) },
                { "P6", RectFromModule(565, 128, 643, 170) }
            };
        }

        public void SetVisibleSensorCount(int sensorCount)
        {
            if (sensorCount < 4)
            {
                VisibleSensorCount = 4;
                return;
            }

            if (sensorCount > 6)
            {
                VisibleSensorCount = 6;
                return;
            }

            VisibleSensorCount = sensorCount;
        }

        public void UpdateValue(int sensorNumber, double value)
        {
            if (sensorNumber < 1 || sensorNumber > Values.Length)
            {
                return;
            }

            Values[sensorNumber - 1] = value;
        }

        public void UpdateValues(double p1, double p2, double p3, double p4, double p5, double p6)
        {
            Values[0] = p1;
            Values[1] = p2;
            Values[2] = p3;
            Values[3] = p4;
            Values[4] = p5;
            Values[5] = p6;
        }

        public void Draw(Graphics graphics)
        {
            graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            using (Font valueFont = CreateFont(20F, FontStyle.Bold))
            {
                for (int i = 0; i < VisibleSensorCount; i++)
                {
                    string name = "P" + (i + 1);
                    using (Brush brush = new SolidBrush(_valueColors[i]))
                    {
                        DrawText(graphics, ValueRects[name], Values[i].ToString("0.00"), valueFont, brush);
                    }
                }
            }
        }

        private Font CreateFont(float size, FontStyle style)
        {
            return new Font("Pretandard", size, style, GraphicsUnit.Point, 129);
        }

        private void DrawText(Graphics graphics, Rectangle rect, string text, Font font, Brush brush)
        {
            using (StringFormat format = new StringFormat())
            {
                format.Alignment = StringAlignment.Center;
                format.LineAlignment = StringAlignment.Center;
                format.Trimming = StringTrimming.EllipsisCharacter;
                format.FormatFlags = StringFormatFlags.NoWrap;

                graphics.DrawString(text, font, brush, rect, format);
            }
        }

        private Rectangle RectFromModule(int left, int top, int right, int bottom)
        {
            return RectHelper.FromLTRB(Bounds.Left + left, Bounds.Top + top, Bounds.Left + right, Bounds.Top + bottom);
        }
    }
}
