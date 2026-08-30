using System.Drawing;
using System.Windows.Forms;

namespace JusungLevel_V2
{
    public class FormGuidancePopup : Form
    {
        private readonly Image _guidanceImage;

        public FormGuidancePopup(Image guidanceImage)
        {
            _guidanceImage = (Image)guidanceImage.Clone();

            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            TopMost = true;
            ClientSize = _guidanceImage.Size;
            BackgroundImage = _guidanceImage;
            BackgroundImageLayout = ImageLayout.None;

            Click += (sender, e) => Close();
            Deactivate += (sender, e) => Close();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                BackgroundImage = null;
                _guidanceImage.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}


