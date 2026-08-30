using JusungLevel_V2.UserControls;
using System;
using System.Windows.Forms;

namespace JusungLevel_V2
{
    public partial class FormMain : Form
    {
        private UcRecording _ucRecording;
        private UcFlatness _ucFlatness;
        private Control _activeContent;
        private PageKind _activePage;

        public FormMain()
        {
            InitializeComponent();
            Text = ApplicationVersion.MainFormTitle;
            ShowRecording();
        }

        private void FormMain_Load(object sender, EventArgs e)
        {
        }

        private void ShowRecording()
        {
            if (!CanChangePage(PageKind.Leveling))
            {
                return;
            }

            if (_ucRecording == null)
            {
                _ucRecording = new UcRecording();
                _ucRecording.LevelingRequested += ucRecording_LevelingRequested;
                _ucRecording.FlatnessRequested += ucRecording_FlatnessRequested;
            }

            ShowContent(_ucRecording, PageKind.Leveling);
        }

        private void ShowFlatness()
        {
            if (!CanChangePage(PageKind.Flatness))
            {
                return;
            }

            if (_ucFlatness == null)
            {
                _ucFlatness = new UcFlatness();
                _ucFlatness.LevelingRequested += ucFlatness_LevelingRequested;
                _ucFlatness.FlatnessRequested += ucFlatness_FlatnessRequested;
            }

            ShowContent(_ucFlatness, PageKind.Flatness);
        }

        private void ShowContent(Control content, PageKind page)
        {
            if (_activeContent == content)
            {
                return;
            }

            if (_activeContent != null)
            {
                _activeContent.Visible = false;
            }

            if (content.Parent == null)
            {
                content.Location = System.Drawing.Point.Empty;
                panelFrame.Controls.Add(content);
            }

            content.Visible = true;
            content.BringToFront();
            _activeContent = content;
            _activePage = page;
        }

        private bool CanChangePage(PageKind targetPage)
        {
            if (_activePage == PageKind.None || _activePage == targetPage)
            {
                return true;
            }

            bool isCommunicating = (_ucRecording != null && _ucRecording.IsCommunicationConnected)
                || (_ucFlatness != null && _ucFlatness.IsCommunicationConnected);

            if (!isCommunicating)
            {
                return true;
            }

            MessageBox.Show(
                this,
                "통신 연결 중에는 화면을 전환할 수 없습니다.\r\n통신 연결을 종료한 후 다시 시도하세요.",
                "화면 전환 제한",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);

            return false;
        }

        private void ucRecording_LevelingRequested(object sender, EventArgs e)
        {
            ShowRecording();
        }

        private void ucRecording_FlatnessRequested(object sender, EventArgs e)
        {
            ShowFlatness();
        }

        private void ucFlatness_LevelingRequested(object sender, EventArgs e)
        {
            ShowRecording();
        }

        private void ucFlatness_FlatnessRequested(object sender, EventArgs e)
        {
            ShowFlatness();
        }

        private enum PageKind
        {
            None,
            Leveling,
            Flatness
        }
    }
}
