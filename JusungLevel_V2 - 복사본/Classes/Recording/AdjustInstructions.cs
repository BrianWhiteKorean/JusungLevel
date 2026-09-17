using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace JusungLevel_V2.Classes.Recording
{
    /// <summary>
    /// 지시권장액션
    /// </summary>
    public class AdjustInstructions
    {
        private const double DisplayEpsilon = 0.000001;
        private const double SpecRange = 0.10;
        private const double DirectionRange = 0.20;
        private readonly BoltAdjustment[] _boltAdjustments;

        public Rectangle Bounds { get; set; }

        public AdjustInstructions(int left, int top, int right, int bottom)
        {
            Bounds = RectHelper.FromLTRB(left, top, right, bottom);

            // BoltAdjustment 의 생성자 호출에 대한 설명 :
            // BoltAdjustment(name, cardLeft, specInRect, amountRect, mmUnitRect, upButtonRect, downButtonRect)
            // Rectangle 값은 AdjustInstructions 영역 안의 x, y, width, height 좌표다.
            _boltAdjustments = new[]
            {
                new BoltAdjustment("P1", 8,                                 // cardLeft
                                        new Rectangle(52, 86, 122, 22),     // specInRect
                                        new Rectangle(14, 135, 172, 36),    // amountRect
                                        new Rectangle(138, 150, 32, 12),    // mmUnitRect
                                        new Rectangle(21, 181, 91, 28),     // upButtonRect
                                        new Rectangle(115, 181, 92, 28)),   // downButtonRect

                new BoltAdjustment("P2", 216,                               // cardLeft
                                        new Rectangle(270, 86, 122, 22),    // specInRect
                                        new Rectangle(228, 135, 172, 36),   // amountRect
                                        new Rectangle(354, 150, 32, 12),    // mmUnitRect
                                        new Rectangle(238, 181, 91, 28),    // upButtonRect
                                        new Rectangle(333, 181, 92, 28)),   // downButtonRect

                new BoltAdjustment("P3", 424,                               // cardLeft
                                        new Rectangle(488, 86, 122, 22),    // specInRect
                                        new Rectangle(448, 135, 172, 36),   // amountRect
                                        new Rectangle(573, 150, 32, 12),    // mmUnitRect
                                        new Rectangle(456, 181, 91, 28),    // upButtonRect
                                        new Rectangle(551, 181, 92, 28)),   // downButtonRect

                new BoltAdjustment("P4", 632,                               // cardLeft
                                        new Rectangle(708, 86, 122, 22),    // specInRect
                                        new Rectangle(666, 135, 172, 36),   // amountRect
                                        new Rectangle(790, 150, 32, 12),    // mmUnitRect
                                        new Rectangle(674, 181, 91, 28),    // upButtonRect
                                        new Rectangle(769, 181, 92, 28))    // downButtonRect
            };
        }

        public void UpdateMeasurements(double p1, double p2, double p3, double p4, double average)
        {
            UpdateBolt(_boltAdjustments[0], p1, average);
            UpdateBolt(_boltAdjustments[1], p2, average);
            UpdateBolt(_boltAdjustments[2], p3, average);
            UpdateBolt(_boltAdjustments[3], p4, average);
        }

        public void ClearMeasurements()
        {
            foreach (BoltAdjustment adjustment in _boltAdjustments)
            {
                adjustment.HasMeasurement = false;
                adjustment.IsSpecIn = false;
                adjustment.RequiredAdjustment = 0.0;
                adjustment.Direction = AdjustmentDirection.None;
            }
        }

        public void Draw(Graphics graphics, Font baseFont)
        {
            graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;

            using (Font specFont = CreateSpecFont(baseFont))
            using (Font amountFont = new Font(baseFont.FontFamily, 16F, FontStyle.Bold))
            using (Font buttonFont = new Font(baseFont.FontFamily, 13F, FontStyle.Bold))
            {
                foreach (BoltAdjustment adjustment in _boltAdjustments)
                {
                    DrawBoltAdjustment(graphics, adjustment, specFont, amountFont, buttonFont);
                }
            }
        }

        private void UpdateBolt(BoltAdjustment adjustment, double currentHeight, double average)
        {
            adjustment.HasMeasurement = !double.IsNaN(currentHeight) && !double.IsNaN(average);

            if (!adjustment.HasMeasurement)
            {
                adjustment.IsSpecIn = false;
                adjustment.RequiredAdjustment = 0.0;
                adjustment.Direction = AdjustmentDirection.None;
                return;
            }

            double lowerSpecLimit = average - SpecRange;
            double upperSpecLimit = average + SpecRange;
            double lowerDirectionLimit = average - DirectionRange;
            double upperDirectionLimit = average + DirectionRange;

            // SpecRange 는 현재 포인트가 평균 기준 허용 범위 안에 있는지 판단한다.
            // DirectionRange 는 실제 조정 방향(UP/DOWN)을 깜박임으로 안내할지 판단하는 더 넓은 기준이다.
            adjustment.IsSpecIn = lowerSpecLimit < currentHeight && currentHeight < upperSpecLimit;

            if (currentHeight <= lowerDirectionLimit)
            {
                adjustment.Direction = AdjustmentDirection.Up;
            }
            else if (currentHeight >= upperDirectionLimit)
            {
                adjustment.Direction = AdjustmentDirection.Down;
            }
            else
            {
                adjustment.Direction = AdjustmentDirection.None;
            }

            // 조절 필요량은 현재 높이가 SpecRange 밖에 있을 때 허용 범위 경계까지 이동해야 하는 보정값이다.
            // 낮으면 양수(UP), 높으면 음수(DOWN), 범위 안이면 0.00으로 표시한다.
            if (currentHeight <= lowerSpecLimit)
            {
                adjustment.RequiredAdjustment = lowerSpecLimit - currentHeight;
            }
            else if (currentHeight >= upperSpecLimit)
            {
                adjustment.RequiredAdjustment = upperSpecLimit - currentHeight;
            }
            else
            {
                adjustment.RequiredAdjustment = 0.0;
            }
        }

        private void DrawBoltAdjustment(Graphics graphics, BoltAdjustment adjustment, Font specFont, Font amountFont, Font buttonFont)
        {
            Rectangle specRect = RectFromModule(adjustment.SpecRect.Left, adjustment.SpecRect.Top, adjustment.SpecRect.Right, adjustment.SpecRect.Bottom);
            Rectangle amountRect = RectFromModule(adjustment.AmountRect.Left, adjustment.AmountRect.Top, adjustment.AmountRect.Right, adjustment.AmountRect.Bottom);
            Rectangle mmUnitRect = RectFromModule(adjustment.MmUnitRect.Left, adjustment.MmUnitRect.Top, adjustment.MmUnitRect.Right, adjustment.MmUnitRect.Bottom);
            Rectangle upRect = RectFromModule(adjustment.UpButtonRect.Left, adjustment.UpButtonRect.Top, adjustment.UpButtonRect.Right, adjustment.UpButtonRect.Bottom);
            Rectangle downRect = RectFromModule(adjustment.DownButtonRect.Left, adjustment.DownButtonRect.Top, adjustment.DownButtonRect.Right, adjustment.DownButtonRect.Bottom);

            Color specColor = adjustment.HasMeasurement && adjustment.IsSpecIn
                ? Color.FromArgb(0, 180, 255)
                : Color.FromArgb(120, 126, 130);
            Color amountColor = GetAmountColor(adjustment.RequiredAdjustment);

            DrawCenteredText(graphics, "Spec In", specFont, specColor, specRect);
            // FormatAdjustment 에서 조절 필요량 숫자만 만든 뒤 amountRect 영역에 그린다.
            DrawCenteredText(graphics, FormatAdjustment(adjustment.RequiredAdjustment), amountFont, amountColor, amountRect);
            DrawMmUnit(graphics, adjustment.RequiredAdjustment, mmUnitRect);
            bool blinkOn = DateTime.Now.Second % 2 == 0;
            bool upActive = adjustment.Direction == AdjustmentDirection.Up && blinkOn;
            bool downActive = adjustment.Direction == AdjustmentDirection.Down && blinkOn;

            DrawDirectionButton(graphics, upRect, upActive ? Properties.Resources.Up_Enable : Properties.Resources.Up_Disable);
            DrawDirectionButton(graphics, downRect, downActive ? Properties.Resources.Down_Enable : Properties.Resources.Down_Disable);
        }

        private Font CreateSpecFont(Font baseFont)
        {
            try
            {
                Font font = new Font("Pretendard", 10F, FontStyle.Regular);
                if (font.Name.IndexOf("Pretendard", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return font;
                }

                font.Dispose();
            }
            catch
            {
            }

            try
            {
                Font font = new Font("Pretendard-Regular", 10F, FontStyle.Regular);
                if (font.Name.IndexOf("Pretendard", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return font;
                }

                font.Dispose();
            }
            catch
            {
            }

            return new Font(baseFont.FontFamily, 10F, FontStyle.Regular);
        }

        private void DrawMmUnit(Graphics graphics, double adjustment, Rectangle rect)
        {
            Image image = GetMmUnitImage(adjustment);
            if (image == null)
            {
                return;
            }

            graphics.DrawImage(image, rect);
        }

        private Image GetMmUnitImage(double adjustment)
        {
            if (adjustment > DisplayEpsilon)
            {
                return Properties.Resources.mm_Plus;
            }

            if (adjustment < -DisplayEpsilon)
            {
                return Properties.Resources.mm_Minus;
            }

            return Properties.Resources.mm_Gray;
        }

        private Color GetAmountColor(double adjustment)
        {
            if (adjustment > DisplayEpsilon)
            {
                return Color.FromArgb(130, 220, 65);
            }

            if (adjustment < -DisplayEpsilon)
            {
                return Color.FromArgb(255, 125, 35);
            }

            return Color.FromArgb(150, 150, 150);
        }

        private string FormatAdjustment(double adjustment)
        {
            if (Math.Abs(adjustment) <= DisplayEpsilon)
            {
                return "0.00";
            }

            return adjustment.ToString("+0.00;-0.00");
        }

        private Rectangle RectFromModule(int left, int top, int right, int bottom)
        {
            return RectHelper.FromLTRB(Bounds.Left + left, Bounds.Top + top, Bounds.Left + right, Bounds.Top + bottom);
        }

        private void DrawDirectionButton(Graphics graphics, Rectangle rect, Image image)
        {
            if (image == null)
            {
                return;
            }

            graphics.DrawImage(image, rect);
        }

        private void DrawCenteredText(Graphics graphics, string text, Font font, Color color, Rectangle rect)
        {
            DrawText(graphics, text, font, color, rect, StringAlignment.Center);
        }

        private void DrawText(Graphics graphics, string text, Font font, Color color, Rectangle rect, StringAlignment alignment)
        {
            using (SolidBrush brush = new SolidBrush(color))
            using (StringFormat format = new StringFormat())
            {
                format.Alignment = alignment;
                format.LineAlignment = StringAlignment.Center;
                format.Trimming = StringTrimming.EllipsisCharacter;
                format.FormatFlags = StringFormatFlags.NoWrap;

                graphics.DrawString(text, font, brush, rect, format);
            }
        }

        private class BoltAdjustment
        {
            public BoltAdjustment(string name, int left, Rectangle specRect, Rectangle amountRect, Rectangle mmUnitRect, Rectangle upButtonRect, Rectangle downButtonRect)
            {
                Name = name;
                Left = left;
                SpecRect = specRect;
                AmountRect = amountRect;
                MmUnitRect = mmUnitRect;
                UpButtonRect = upButtonRect;
                DownButtonRect = downButtonRect;
                IsSpecIn = true;
            }

            public string Name { get; private set; }
            public int Left { get; private set; }
            public Rectangle SpecRect { get; private set; }
            public Rectangle AmountRect { get; private set; }
            public Rectangle MmUnitRect { get; private set; }
            public Rectangle UpButtonRect { get; private set; }
            public Rectangle DownButtonRect { get; private set; }
            public bool HasMeasurement { get; set; }
            public bool IsSpecIn { get; set; }
            public double RequiredAdjustment { get; set; }
            public AdjustmentDirection Direction { get; set; }
        }

        private enum AdjustmentDirection
        {
            None,
            Up,
            Down
        }
    }
}




