using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Text;

namespace JusungLevel_V2.Classes
{
    public static class PdfImageWriter
    {
        public static void SaveBitmapAsPdf(Bitmap bitmap, string fileName)
        {
            byte[] imageBytes;

            using (MemoryStream imageStream = new MemoryStream())
            {
                bitmap.Save(imageStream, ImageFormat.Jpeg);
                imageBytes = imageStream.ToArray();
            }

            double pageWidth = bitmap.Width;
            double pageHeight = bitmap.Height;
            string pageWidthText = pageWidth.ToString("0.###", CultureInfo.InvariantCulture);
            string pageHeightText = pageHeight.ToString("0.###", CultureInfo.InvariantCulture);
            string content = string.Format(
                CultureInfo.InvariantCulture,
                "q\n{0} 0 0 {1} 0 0 cm\n/Im0 Do\nQ\n",
                pageWidthText,
                pageHeightText);
            byte[] contentBytes = Encoding.ASCII.GetBytes(content);

            using (FileStream stream = new FileStream(fileName, FileMode.Create, FileAccess.Write))
            {
                List<long> offsets = new List<long>();

                WriteAscii(stream, "%PDF-1.4\n");
                offsets.Add(0);

                offsets.Add(stream.Position);
                WriteAscii(stream, "1 0 obj\n<< /Type /Catalog /Pages 2 0 R >>\nendobj\n");

                offsets.Add(stream.Position);
                WriteAscii(stream, "2 0 obj\n<< /Type /Pages /Kids [3 0 R] /Count 1 >>\nendobj\n");

                offsets.Add(stream.Position);
                WriteAscii(stream, string.Format(
                    CultureInfo.InvariantCulture,
                    "3 0 obj\n<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {0} {1}] /Resources << /XObject << /Im0 4 0 R >> >> /Contents 5 0 R >>\nendobj\n",
                    pageWidthText,
                    pageHeightText));

                offsets.Add(stream.Position);
                WriteAscii(stream, string.Format(
                    CultureInfo.InvariantCulture,
                    "4 0 obj\n<< /Type /XObject /Subtype /Image /Width {0} /Height {1} /ColorSpace /DeviceRGB /BitsPerComponent 8 /Filter /DCTDecode /Length {2} >>\nstream\n",
                    bitmap.Width,
                    bitmap.Height,
                    imageBytes.Length));
                stream.Write(imageBytes, 0, imageBytes.Length);
                WriteAscii(stream, "\nendstream\nendobj\n");

                offsets.Add(stream.Position);
                WriteAscii(stream, string.Format(
                    CultureInfo.InvariantCulture,
                    "5 0 obj\n<< /Length {0} >>\nstream\n",
                    contentBytes.Length));
                stream.Write(contentBytes, 0, contentBytes.Length);
                WriteAscii(stream, "endstream\nendobj\n");

                long xrefOffset = stream.Position;
                WriteAscii(stream, "xref\n0 6\n");
                WriteAscii(stream, "0000000000 65535 f \n");

                for (int i = 1; i < offsets.Count; i++)
                {
                    WriteAscii(stream, offsets[i].ToString("0000000000", CultureInfo.InvariantCulture) + " 00000 n \n");
                }

                WriteAscii(stream, "trailer\n<< /Size 6 /Root 1 0 R >>\nstartxref\n");
                WriteAscii(stream, xrefOffset.ToString(CultureInfo.InvariantCulture));
                WriteAscii(stream, "\n%%EOF\n");
            }
        }

        private static void WriteAscii(Stream stream, string text)
        {
            byte[] bytes = Encoding.ASCII.GetBytes(text);
            stream.Write(bytes, 0, bytes.Length);
        }
    }
}




