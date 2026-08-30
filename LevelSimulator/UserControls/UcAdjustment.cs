using System;
using System.Drawing;
using System.Windows.Forms;

namespace LevelSimulator.UserControls
{
    public partial class UcAdjustment : UserControl
    {
        private const int TrackScale = 100;
        private bool _isUpdating;

        public event EventHandler ApplyRequested;
        public event EventHandler ValueChanged;

        public UcAdjustment()
            : this("P1 (Left-Front)", "P1", Color.RoyalBlue)
        {
        }

        public UcAdjustment(string sName)
            : this(sName, sName, Color.RoyalBlue)
        {
        }

        public UcAdjustment(string displayName, string channel, Color accentColor)
        {
            InitializeComponent();

            DisplayName = displayName;
            Channel = channel;
            AccentColor = accentColor;
            Value = 0m;
        }

        public string DisplayName
        {
            get { return labelName.Text; }
            set { labelName.Text = value; }
        }

        public string Channel { get; set; }

        public Color AccentColor
        {
            get { return panel2.BackColor; }
            set { panel2.BackColor = value; }
        }

        public decimal Value
        {
            get { return numericUpDown1.Value; }
            set
            {
                decimal bounded = Math.Max(numericUpDown1.Minimum, Math.Min(numericUpDown1.Maximum, value));

                _isUpdating = true;
                numericUpDown1.Value = bounded;
                trackBar1.Value = Decimal.ToInt32(bounded * TrackScale);
                _isUpdating = false;
                OnValueChanged(EventArgs.Empty);
            }
        }

        private void TrackBar1_ValueChanged(object sender, EventArgs e)
        {
            if (_isUpdating)
            {
                return;
            }

            _isUpdating = true;
            numericUpDown1.Value = trackBar1.Value / (decimal)TrackScale;
            _isUpdating = false;
            OnValueChanged(EventArgs.Empty);
        }

        private void NumericUpDown1_ValueChanged(object sender, EventArgs e)
        {
            if (_isUpdating)
            {
                return;
            }

            _isUpdating = true;
            trackBar1.Value = Decimal.ToInt32(numericUpDown1.Value * TrackScale);
            _isUpdating = false;
            OnValueChanged(EventArgs.Empty);
        }

        private void BtnApply_Click(object sender, EventArgs e)
        {
            ApplyRequested?.Invoke(this, EventArgs.Empty);
        }

        private void OnValueChanged(EventArgs e)
        {
            ValueChanged?.Invoke(this, e);
        }
    }
}
