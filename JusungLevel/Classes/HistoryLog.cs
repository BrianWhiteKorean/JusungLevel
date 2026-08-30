using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace JusungLevel.Classes
{
    public class LevelingHistoryEntry
    {
        public int No { get; private set; }
        public DateTime MeasuredAt { get; private set; }
        public double P1 { get; private set; }
        public double P2 { get; private set; }
        public double P3 { get; private set; }
        public double P4 { get; private set; }
        public double HeightAvg { get; private set; }
        public double Flatness { get; private set; }
        public double TiltX { get; private set; }
        public double TiltY { get; private set; }
        public string Result { get; private set; }
        public string Note { get; private set; }

        public LevelingHistoryEntry(int no, DateTime measuredAt, double p1, double p2, double p3, double p4, double heightAvg, double flatness, double tiltX, double tiltY, string result, string note)
        {
            No = no;
            MeasuredAt = measuredAt;
            P1 = p1;
            P2 = p2;
            P3 = p3;
            P4 = p4;
            HeightAvg = heightAvg;
            Flatness = flatness;
            TiltX = tiltX;
            TiltY = tiltY;
            Result = result;
            Note = note;
        }
    }

    public class HistoryLog
    {
        private readonly List<LevelingHistoryEntry> _entries = new List<LevelingHistoryEntry>();
        private int _nextNo = 1;

        public Rectangle Bounds { get; set; }
        public Rectangle ExportButtonBounds { get; private set; }
        public Rectangle ClearButtonBounds { get; private set; }

        public HistoryLog(int left, int top, int right, int bottom)
        {
            Bounds = RectHelper.FromLTRB(left, top, right, bottom);
            ResetLayout();
        }

        public void ResetLayout()
        {
            ExportButtonBounds = RectFromModule(976, 44, 1126, 93);
            ClearButtonBounds = RectFromModule(976, 103, 1126, 151);
        }

        public void Add(LevelingResult levelingResult, string note)
        {
            if (!levelingResult.HasResult)
            {
                return;
            }

            Add(levelingResult.CreateHistoryEntry(_nextNo++, note));
        }

        public void Add(LevelingHistoryEntry entry)
        {
            _entries.Add(entry);
            _nextNo = Math.Max(_nextNo, entry.No + 1);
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

        public void ExportCsv(IWin32Window owner)
        {
            using (SaveFileDialog dialog = new SaveFileDialog())
            {
                dialog.Title = "Export History Log";
                dialog.Filter = "CSV Files (*.csv)|*.csv|All Files (*.*)|*.*";
                dialog.FileName = "HistoryLog_" + DateTime.Now.ToString("yyMMdd") + ".csv";
                dialog.DefaultExt = "csv";
                dialog.AddExtension = true;

                //owner�� �����ϸ� ���� ��ȭ���ڰ� ���� ���� ���ӵ� ��� â���� ���.
                if (dialog.ShowDialog(owner) == DialogResult.OK)
                {
                    File.WriteAllText(dialog.FileName, BuildCsv(), Encoding.UTF8);
                }
            }
        }

        public void Draw(Graphics graphics, Font baseFont)
        {
            graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            using (Font rowFont = new Font(baseFont.FontFamily, 9F, FontStyle.Regular))
            using (Font resultFont = new Font(baseFont.FontFamily, 9F, FontStyle.Bold))
            using (SolidBrush textBrush = new SolidBrush(Color.White))
            using (SolidBrush okBrush = new SolidBrush(Color.FromArgb(95, 215, 35)))
            using (SolidBrush ngBrush = new SolidBrush(Color.FromArgb(255, 45, 30)))
            using (SolidBrush backgroundBrush = new SolidBrush(Color.FromArgb(14, 24, 42)))
            {
                int rowTop = Bounds.Top + 73;
                int rowHeight = 23;

                graphics.FillRectangle(backgroundBrush, new Rectangle(Bounds.Left + 10, rowTop, 956, rowHeight * 3));

                foreach (var entry in _entries.OrderByDescending(x => x.No).Take(3))
                {
                    DrawEntry(graphics, entry, rowTop, rowHeight, rowFont, resultFont, textBrush, okBrush, ngBrush);
                    rowTop += rowHeight;
                }
            }
        }

        private Rectangle RectFromModule(int left, int top, int right, int bottom)
        {
            return RectHelper.FromLTRB(Bounds.Left + left, Bounds.Top + top, Bounds.Left + right, Bounds.Top + bottom);
        }

        private void DrawEntry(Graphics graphics, LevelingHistoryEntry entry, int top, int height, Font rowFont, Font resultFont, Brush textBrush, Brush okBrush, Brush ngBrush)
        {
            using (SolidBrush backgroundBrush = new SolidBrush(Color.FromArgb(14, 24, 42)))
            {
                graphics.FillRectangle(backgroundBrush, new Rectangle(Bounds.Left + 10, top, 956, height));
            }

            DrawText(graphics, entry.No.ToString(), rowFont, textBrush, new Rectangle(Bounds.Left + 10, top, 50, height), StringAlignment.Center);
            DrawText(graphics, entry.MeasuredAt.ToString("yyyy-MM-dd HH:mm:ss"), rowFont, textBrush, new Rectangle(Bounds.Left + 61, top, 170, height), StringAlignment.Center);
            DrawText(graphics, entry.HeightAvg.ToString("0.00"), rowFont, textBrush, new Rectangle(Bounds.Left + 232, top, 101, height), StringAlignment.Center);
            DrawText(graphics, entry.Flatness.ToString("0.00"), rowFont, textBrush, new Rectangle(Bounds.Left + 334, top, 120, height), StringAlignment.Center);
            DrawText(graphics, entry.TiltX.ToString("0.00"), rowFont, textBrush, new Rectangle(Bounds.Left + 455, top, 120, height), StringAlignment.Center);
            DrawText(graphics, entry.TiltY.ToString("0.00"), rowFont, textBrush, new Rectangle(Bounds.Left + 576, top, 120, height), StringAlignment.Center);
            DrawText(graphics, entry.Result, resultFont, entry.Result == "OK" ? okBrush : ngBrush, new Rectangle(Bounds.Left + 697, top, 70, height), StringAlignment.Center);
            DrawText(graphics, string.IsNullOrEmpty(entry.Note) ? "-" : entry.Note, rowFont, textBrush, new Rectangle(Bounds.Left + 768, top, 198, height), StringAlignment.Center);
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

        private string BuildCsv()
        {
            StringBuilder builder = new StringBuilder();
            builder.AppendLine("No,Date / Time,P1 (mm),P2 (mm),P3 (mm),P4 (mm),Avg (mm),Flatness (mm),Tilt X (mm),Tilt Y (mm),Result,Note");

            foreach (var entry in _entries.OrderByDescending(x => x.No))
            {
                builder.AppendLine(string.Join(",",
                    EscapeCsv(entry.No.ToString()),
                    EscapeCsv(entry.MeasuredAt.ToString("yyyy-MM-dd HH:mm:ss")),
                    EscapeCsv(entry.P1.ToString("0.00")),
                    EscapeCsv(entry.P2.ToString("0.00")),
                    EscapeCsv(entry.P3.ToString("0.00")),
                    EscapeCsv(entry.P4.ToString("0.00")),
                    EscapeCsv(entry.HeightAvg.ToString("0.00")),
                    EscapeCsv(entry.Flatness.ToString("0.00")),
                    EscapeCsv(entry.TiltX.ToString("0.00")),
                    EscapeCsv(entry.TiltY.ToString("0.00")),
                    EscapeCsv(entry.Result),
                    EscapeCsv(entry.Note)));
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
    }
}
