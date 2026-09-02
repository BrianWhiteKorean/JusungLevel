using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using JusungLevel_V2.Properties;

namespace JusungLevel_V2.Classes.Flatness
{
    public class FlatnessHistoryEntry
    {
        public int No { get; private set; }
        public DateTime MeasuredAt { get; private set; }
        public double P1 { get; private set; }
        public double P2 { get; private set; }
        public double P3 { get; private set; }
        public double P4 { get; private set; }
        public double P5 { get; private set; }
        public double P6 { get; private set; }
        public double Average { get; private set; }
        public double OnlyFlatness { get; private set; }
        public double LevelFlatnessMin { get; private set; }
        public double LevelFlatnessMax { get; private set; }
        public double LevelFlatnessRange { get; private set; }
        public double LevelMinMaxOffset { get; private set; }
        public string Result { get; private set; }

        public FlatnessHistoryEntry(
            int no,
            DateTime measuredAt,
            double p1,
            double p2,
            double p3,
            double p4,
            double p5,
            double p6,
            double average,
            double onlyFlatness,
            double levelFlatnessMin,
            double levelFlatnessMax,
            double levelFlatnessRange,
            double levelMinMaxOffset,
            string result)
        {
            No = no;
            MeasuredAt = measuredAt;
            P1 = p1;
            P2 = p2;
            P3 = p3;
            P4 = p4;
            P5 = p5;
            P6 = p6;
            Average = average;
            OnlyFlatness = onlyFlatness;
            LevelFlatnessMin = levelFlatnessMin;
            LevelFlatnessMax = levelFlatnessMax;
            LevelFlatnessRange = levelFlatnessRange;
            LevelMinMaxOffset = levelMinMaxOffset;
            Result = result == "OK" ? "OK" : "REJECT";
        }
    }

    public class HistoryLog
    {
        private readonly List<FlatnessHistoryEntry> _entries = new List<FlatnessHistoryEntry>();
        private int _nextNo = 1;

        public Rectangle Bounds { get; private set; }
        public Rectangle ExportButtonBounds { get; private set; }
        public Rectangle ClearButtonBounds { get; private set; }

        public HistoryLog(int left, int top, int right, int bottom)
        {
            Bounds = RectHelper.FromLTRB(left, top, right, bottom);
            ResetLayout();
            LoadDefaultEntry();
        }

        public void ResetLayout()
        {
            ExportButtonBounds = RectFromModule(1250, 44, 1400, 93);
            ClearButtonBounds = RectFromModule(1250, 103, 1400, 152);
        }

        public void Add(FlatnessHistoryEntry entry)
        {
            _entries.Add(entry);
            _nextNo = Math.Max(_nextNo, entry.No + 1);
        }

        public void AddFromResult(
            MeasurementResult measurementResult,
            double p1,
            double p2,
            double p3,
            double p4,
            double p5,
            double p6)
        {
            Add(new FlatnessHistoryEntry(
                _nextNo++,
                DateTime.Now,
                p1,
                p2,
                p3,
                p4,
                p5,
                p6,
                measurementResult.Average,
                measurementResult.MainDiskFlatness,
                measurementResult.HorizontalVerticalMin,
                measurementResult.HorizontalVerticalMax,
                measurementResult.HorizontalVerticalFlatness,
                measurementResult.HorizontalVerticalMin - measurementResult.HorizontalVerticalMax,
                measurementResult.Result));
        }

        public void Clear()
        {
            _entries.Clear();
        }

        public bool HandleClick(Point location, IWin32Window owner)
        {
            if (ExportButtonBounds.Contains(location))
            {
                ExportCsv(owner);
                return true;
            }

            if (ClearButtonBounds.Contains(location))
            {
                Clear();
                return true;
            }

            return false;
        }

        public bool IsClickable(Point location)
        {
            return ExportButtonBounds.Contains(location) || ClearButtonBounds.Contains(location);
        }

        public void ExportCsv(IWin32Window owner)
        {
            using (SaveFileDialog dialog = new SaveFileDialog())
            {
                dialog.Title = "Export Flatness History Log";
                dialog.Filter = "CSV Files (*.csv)|*.csv|All Files (*.*)|*.*";
                dialog.FileName = "FlatnessHistoryLog_" + DateTime.Now.ToString("yyMMdd") + ".csv";
                dialog.DefaultExt = "csv";
                dialog.AddExtension = true;

                if (dialog.ShowDialog(owner) == DialogResult.OK)
                {
                    File.WriteAllText(dialog.FileName, BuildCsv(), Encoding.UTF8);
                }
            }
        }

        public void Draw(Graphics graphics)
        {
            graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            using (Font rowFont = CreateFont(9F, FontStyle.Regular))
            using (Font resultFont = CreateFont(9F, FontStyle.Bold))
            using (Brush textBrush = new SolidBrush(Color.White))
            using (Brush okBrush = new SolidBrush(Color.White))
            using (Brush rejectBrush = new SolidBrush(Color.FromArgb(255, 75, 30)))
            {
                int rowTop = Bounds.Top + 70;
                int rowHeight = 27;

                foreach (FlatnessHistoryEntry entry in _entries.OrderByDescending(x => x.No).Take(3))
                {
                    DrawEntry(graphics, entry, rowTop, rowHeight, rowFont, resultFont, textBrush, okBrush, rejectBrush);
                    rowTop += rowHeight;
                }
            }
        }

        private void LoadDefaultEntry()
        {
            Add(new FlatnessHistoryEntry(
                _nextNo++,
                new DateTime(2026, 8, 13, 13, 0, 0),
                4.92,
                5.13,
                1.22,
                1.44,
                2.44,
                3.22,
                2.44,
                1.44,
                4.92,
                5.13,
                0.21,
                -0.45,
                "OK"));
        }

        private void DrawEntry(
            Graphics graphics,
            FlatnessHistoryEntry entry,
            int top,
            int height,
            Font rowFont,
            Font resultFont,
            Brush textBrush,
            Brush okBrush,
            Brush rejectBrush)
        {
            DrawText(graphics, entry.No.ToString(), rowFont, textBrush, RectFromModule(10, top - Bounds.Top, 60, top - Bounds.Top + height), StringAlignment.Center);
            DrawText(graphics, entry.MeasuredAt.ToString("yyyy.MM.dd / HH:mm"), rowFont, textBrush, RectFromModule(60, top - Bounds.Top, 230, top - Bounds.Top + height), StringAlignment.Center);
            DrawText(graphics, entry.P1.ToString("0.00"), rowFont, textBrush, RectFromModule(230, top - Bounds.Top, 283, top - Bounds.Top + height), StringAlignment.Center);
            DrawText(graphics, entry.P2.ToString("0.00"), rowFont, textBrush, RectFromModule(283, top - Bounds.Top, 333, top - Bounds.Top + height), StringAlignment.Center);
            DrawText(graphics, entry.P3.ToString("0.00"), rowFont, textBrush, RectFromModule(333, top - Bounds.Top, 388, top - Bounds.Top + height), StringAlignment.Center);
            DrawText(graphics, entry.P4.ToString("0.00"), rowFont, textBrush, RectFromModule(388, top - Bounds.Top, 438, top - Bounds.Top + height), StringAlignment.Center);
            DrawText(graphics, entry.P5.ToString("0.00"), rowFont, textBrush, RectFromModule(438, top - Bounds.Top, 493, top - Bounds.Top + height), StringAlignment.Center);
            DrawText(graphics, entry.P6.ToString("0.00"), rowFont, textBrush, RectFromModule(493, top - Bounds.Top, 543, top - Bounds.Top + height), StringAlignment.Center);
            DrawText(graphics, entry.Average.ToString("0.00"), rowFont, textBrush, RectFromModule(543, top - Bounds.Top, 643, top - Bounds.Top + height), StringAlignment.Center);
            DrawText(graphics, entry.OnlyFlatness.ToString("0.00"), rowFont, textBrush, RectFromModule(643, top - Bounds.Top, 765, top - Bounds.Top + height), StringAlignment.Center);
            DrawText(graphics, FormatLevelFlatness(entry), rowFont, textBrush, RectFromModule(765, top - Bounds.Top, 1145, top - Bounds.Top + height), StringAlignment.Center);
            DrawText(graphics, entry.Result, resultFont, entry.Result == "OK" ? okBrush : rejectBrush, RectFromModule(1145, top - Bounds.Top, 1245, top - Bounds.Top + height), StringAlignment.Center);
        }

        private string FormatLevelFlatness(FlatnessHistoryEntry entry)
        {
            return string.Format(
                "{0:0.00} / {1:0.00} / {2:0.00} - {3:0.00}",
                entry.LevelFlatnessMin,
                entry.LevelFlatnessMax,
                entry.LevelFlatnessRange,
                Math.Abs(entry.LevelMinMaxOffset));
        }

        private string BuildCsv()
        {
            StringBuilder builder = new StringBuilder();
            builder.AppendLine("No,Date / Time,P1 (mm),P2 (mm),P3 (mm),P4 (mm),P5 (mm),P6 (mm),Average (mm),Only Flatness (mm),Level & Flatness Min (mm),Level & Flatness Max (mm),Level & Flatness Max-Min (mm),Level Min/Max Offset (mm),Result");

            foreach (FlatnessHistoryEntry entry in _entries.OrderByDescending(x => x.No))
            {
                builder.AppendLine(string.Join(",",
                    EscapeCsv(entry.No.ToString()),
                    EscapeCsv(entry.MeasuredAt.ToString("yyyy-MM-dd HH:mm:ss")),
                    EscapeCsv(entry.P1.ToString("0.00")),
                    EscapeCsv(entry.P2.ToString("0.00")),
                    EscapeCsv(entry.P3.ToString("0.00")),
                    EscapeCsv(entry.P4.ToString("0.00")),
                    EscapeCsv(entry.P5.ToString("0.00")),
                    EscapeCsv(entry.P6.ToString("0.00")),
                    EscapeCsv(entry.Average.ToString("0.00")),
                    EscapeCsv(entry.OnlyFlatness.ToString("0.00")),
                    EscapeCsv(entry.LevelFlatnessMin.ToString("0.00")),
                    EscapeCsv(entry.LevelFlatnessMax.ToString("0.00")),
                    EscapeCsv(entry.LevelFlatnessRange.ToString("0.00")),
                    EscapeCsv(entry.LevelMinMaxOffset.ToString("0.00")),
                    EscapeCsv(entry.Result)));
            }

            return builder.ToString();
        }

        private string EscapeCsv(string value)
        {
            if (value == null)
            {
                return string.Empty;
            }

            if (value.Contains(",") || value.Contains("\"") || value.Contains("\r") || value.Contains("\n"))
            {
                return "\"" + value.Replace("\"", "\"\"") + "\"";
            }

            return value;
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
