using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using JusungLevel_V2.Classes;
using JusungLevel_V2.Classes.Recording;

namespace JusungLevel_V2
{
    public class FormZeroCalibrationSettings : Form
    {
        private bool _hasLiveValues;
        private readonly double[] _liveValues;
        private readonly Func<SerialSensorFrame> _liveFrameProvider;
        private readonly Timer _liveRefreshTimer = new Timer();
        private readonly Timer _offsetRepeatTimer = new Timer();
        private readonly TextBox[] _offsetInputs = new TextBox[6];
        private readonly Label[] _liveLabels = new Label[6];
        private readonly Label[] _calibratedLabels = new Label[6];
        private int _repeatOffsetIndex = -1;
        private double _repeatOffsetDelta;
        private Button _captureButton;

        public double P1Offset { get { return GetOffsetValue(0); } }
        public double P2Offset { get { return GetOffsetValue(1); } }
        public double P3Offset { get { return GetOffsetValue(2); } }
        public double P4Offset { get { return GetOffsetValue(3); } }
        public double P5Offset { get { return GetOffsetValue(4); } }
        public double P6Offset { get { return GetOffsetValue(5); } }

        public FormZeroCalibrationSettings(SerialSensorFrame liveFrame, bool hasLiveValues, ZeroCalibrationModule calibration)
            : this(liveFrame, hasLiveValues, calibration, null)
        {
        }

        public FormZeroCalibrationSettings(SerialSensorFrame liveFrame, bool hasLiveValues, ZeroCalibrationModule calibration, Func<SerialSensorFrame> liveFrameProvider)
        {
            _hasLiveValues = hasLiveValues;
            _liveFrameProvider = liveFrameProvider;
            _liveValues = new[]
            {
                hasLiveValues ? liveFrame.P1 : 0.0,
                hasLiveValues ? liveFrame.P2 : 0.0,
                hasLiveValues ? liveFrame.P3 : 0.0,
                hasLiveValues ? liveFrame.P4 : 0.0,
                hasLiveValues ? liveFrame.P5 : 0.0,
                hasLiveValues ? liveFrame.P6 : 0.0
            };

            Text = "Zero Calibration";
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = Properties.Resources.popup.Size;
            BackgroundImage = Properties.Resources.popup;
            BackgroundImageLayout = ImageLayout.None;
            BackColor = Color.FromArgb(17, 24, 39);
            ForeColor = Color.White;
            Font = CreateDialogFont(9F);

            BuildGrid(calibration);
            BuildCommandArea();

            KeyPreview = true;
            KeyDown += FormZeroCalibrationSettings_KeyDown;
            RefreshCalibratedValues();
            ConfigureOffsetRepeatTimer();
            ConfigureLiveRefreshTimer();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _liveRefreshTimer.Stop();
            _liveRefreshTimer.Dispose();
            _offsetRepeatTimer.Stop();
            _offsetRepeatTimer.Dispose();

            base.OnFormClosed(e);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (DialogResult == DialogResult.OK)
            {
                for (int i = 0; i < _offsetInputs.Length; i++)
                {
                    double value;
                    if (!TryGetOffsetValue(i, out value))
                    {
                        MessageBox.Show(
                            this,
                            "Zero Offset 값을 숫자로 입력하세요.",
                            "Zero Calibration",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Warning);

                        _offsetInputs[i].Focus();
                        _offsetInputs[i].SelectAll();
                        e.Cancel = true;
                        return;
                    }

                    _offsetInputs[i].Text = FormatOffset(value);
                }
            }

            base.OnFormClosing(e);
        }

        private void ConfigureLiveRefreshTimer()
        {
            if (_liveFrameProvider == null)
            {
                return;
            }

            _liveRefreshTimer.Interval = 200;
            _liveRefreshTimer.Tick += delegate { RefreshLiveValuesFromProvider(); };
            _liveRefreshTimer.Start();
        }

        private void ConfigureOffsetRepeatTimer()
        {
            _offsetRepeatTimer.Interval = 90;
            _offsetRepeatTimer.Tick += delegate
            {
                if (_repeatOffsetIndex >= 0)
                {
                    AdjustOffsetInput(_repeatOffsetIndex, _repeatOffsetDelta);
                }
            };
        }

        private void BuildGrid(ZeroCalibrationModule calibration)
        {
            double[] offsets =
            {
                calibration.P1Offset,
                calibration.P2Offset,
                calibration.P3Offset,
                calibration.P4Offset,
                calibration.P5Offset,
                calibration.P6Offset
            };

            int liveLeft = 154;
            int offsetLeft = 309;
            int spinLeft = 419;
            int calibratedLeft = 443;
            int firstRowTop = 108;
            int rowHeight = 39;

            for (int i = 0; i < _offsetInputs.Length; i++)
            {
                int rowTop = firstRowTop + (i * rowHeight);

                _liveLabels[i] = AddValueLabel(GetLiveValueText(i), liveLeft, rowTop, 145, Color.FromArgb(95, 215, 35));

                TextBox offsetInput = new TextBox
                {
                    Location = new Point(offsetLeft, rowTop + 5),
                    Size = new Size(106, 20),
                    Text = FormatOffset(offsets[i]),
                    TextAlign = HorizontalAlignment.Left
                };
                offsetInput.BackColor = Color.FromArgb(17, 24, 39);
                offsetInput.ForeColor = Color.White;
                offsetInput.BorderStyle = BorderStyle.None;
                offsetInput.TextChanged += delegate { RefreshCalibratedValues(); };
                offsetInput.Leave += delegate(object sender, EventArgs e)
                {
                    NormalizeOffsetInput((TextBox)sender);
                };
                _offsetInputs[i] = offsetInput;
                Controls.Add(offsetInput);

                AddOffsetSpinButtons(i, spinLeft, rowTop);

                Label calibrated = AddValueLabel("0.000", calibratedLeft, rowTop, 145, Color.FromArgb(0, 180, 255));
                _calibratedLabels[i] = calibrated;
            }
        }

        private void AddOffsetSpinButtons(int index, int left, int top)
        {
            Button upButton = CreateOffsetSpinButton(left, top, true);
            Button downButton = CreateOffsetSpinButton(left, top + 12, false);

            AttachOffsetSpinRepeat(upButton, index, 0.001);
            AttachOffsetSpinRepeat(downButton, index, -0.001);

            Controls.Add(upButton);
            Controls.Add(downButton);
        }

        private void AttachOffsetSpinRepeat(Button button, int index, double delta)
        {
            button.MouseDown += delegate(object sender, MouseEventArgs e)
            {
                if (e.Button != MouseButtons.Left)
                {
                    return;
                }

                StartOffsetRepeat(index, delta);
            };
            button.MouseUp += delegate { StopOffsetRepeat(); };
            button.MouseLeave += delegate { StopOffsetRepeat(); };
        }

        private Button CreateOffsetSpinButton(int left, int top, bool isUp)
        {
            Button button = new Button
            {
                Location = new Point(left, top),
                Size = new Size(20, 14),
                Text = string.Empty,
                BackColor = Color.White,
                ForeColor = Color.Black,
                FlatStyle = FlatStyle.Flat,
                TabStop = false
            };

            button.FlatAppearance.BorderColor = Color.FromArgb(180, 185, 190);
            button.FlatAppearance.BorderSize = 1;
            button.Paint += delegate(object sender, PaintEventArgs e)
            {
                DrawOffsetSpinArrow(e.Graphics, button.ClientRectangle, isUp);
            };

            return button;
        }

        private void DrawOffsetSpinArrow(Graphics graphics, Rectangle bounds, bool isUp)
        {
            graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

            int centerX = bounds.Left + bounds.Width / 2;
            int centerY = bounds.Top + bounds.Height / 2;
            Point[] points = isUp
                ? new[]
                {
                    new Point(centerX, centerY - 3),
                    new Point(centerX - 4, centerY + 2),
                    new Point(centerX + 4, centerY + 2)
                }
                : new[]
                {
                    new Point(centerX - 4, centerY - 2),
                    new Point(centerX + 4, centerY - 2),
                    new Point(centerX, centerY + 3)
                };

            using (Brush brush = new SolidBrush(Color.FromArgb(45, 45, 45)))
            {
                graphics.FillPolygon(brush, points);
            }
        }

        private void BuildCommandArea()
        {
            _captureButton = new Button
            {
                Location = new Point(303, 347),
                Size = new Size(138, 84),
                Text = string.Empty,
                FlatStyle = FlatStyle.Flat
            };
            ConfigureDialogImageButton(
                _captureButton,
                Properties.Resources.dlg_btn_CaptureZero,
                Properties.Resources.dlg_btn_CaptureZero_on);
            _captureButton.Click += delegate { CaptureZero(); };
            Controls.Add(_captureButton);

            Button resetButton = new Button
            {
                Location = new Point(450, 347),
                Size = new Size(138, 84),
                Text = string.Empty,
                FlatStyle = FlatStyle.Flat
            };
            ConfigureDialogImageButton(
                resetButton,
                Properties.Resources.dlg_btn_Reset,
                Properties.Resources.dlg_btn_Reset_on);
            resetButton.Click += delegate { ResetOffsets(); };
            Controls.Add(resetButton);

            Button saveButton = new Button
            {
                DialogResult = DialogResult.OK,
                Location = new Point(10, 441),
                Size = Properties.Resources.dlg_btn_Save.Size,
                Text = string.Empty,
                FlatStyle = FlatStyle.Flat
            };
            ConfigureDialogImageButton(
                saveButton,
                Properties.Resources.dlg_btn_Save,
                Properties.Resources.dlg_btn_Save_on);

            Button cancelButton = new Button
            {
                DialogResult = DialogResult.Cancel,
                Location = new Point(304, 441),
                Size = Properties.Resources.dlg_btn_Cancel.Size,
                Text = string.Empty,
                FlatStyle = FlatStyle.Flat
            };
            ConfigureDialogImageButton(
                cancelButton,
                Properties.Resources.dlg_btn_Cancel,
                Properties.Resources.dlg_btn_Cancel_on);

            Controls.Add(saveButton);
            Controls.Add(cancelButton);
        }

        private void ConfigureDialogImageButton(Button button, Image normalImage, Image pressedImage)
        {
            button.BackColor = Color.Transparent;
            button.ForeColor = Color.Transparent;
            button.BackgroundImage = normalImage;
            button.BackgroundImageLayout = ImageLayout.Stretch;
            button.FlatAppearance.BorderSize = 0;
            button.FlatAppearance.MouseDownBackColor = Color.Transparent;
            button.FlatAppearance.MouseOverBackColor = Color.Transparent;
            button.TabStop = false;
            button.UseVisualStyleBackColor = false;
            button.Cursor = Cursors.Hand;

            button.MouseDown += delegate(object sender, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left)
                {
                    ((Button)sender).BackgroundImage = pressedImage;
                }
            };
            button.MouseUp += delegate(object sender, MouseEventArgs e)
            {
                ((Button)sender).BackgroundImage = normalImage;
            };
            button.MouseLeave += delegate(object sender, EventArgs e)
            {
                ((Button)sender).BackgroundImage = normalImage;
            };
        }

        private void FormZeroCalibrationSettings_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                DialogResult = DialogResult.OK;
                Close();
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.Escape)
            {
                DialogResult = DialogResult.Cancel;
                Close();
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
        }

        private Font CreateDialogFont(float size)
        {
            try
            {
                Font font = new Font("Pretendard Medium", size, FontStyle.Regular, GraphicsUnit.Point, 129);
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
                Font font = new Font("Pretendard-Medium", size, FontStyle.Regular, GraphicsUnit.Point, 129);
                if (font.Name.IndexOf("Pretendard", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return font;
                }

                font.Dispose();
            }
            catch
            {
            }

            return new Font("Malgun Gothic", size, FontStyle.Regular, GraphicsUnit.Point, 129);
        }

        private void CaptureZero()
        {
            for (int i = 0; i < _offsetInputs.Length; i++)
            {
                if (!HasValidLiveValue(i))
                {
                    continue;
                }

                _offsetInputs[i].Text = FormatOffset(-_liveValues[i]);
            }

            RefreshCalibratedValues();
        }

        private void ResetOffsets()
        {
            foreach (TextBox input in _offsetInputs)
            {
                input.Text = "0.000";
            }

            RefreshCalibratedValues();
        }

        private void RefreshLiveValuesFromProvider()
        {
            SerialSensorFrame liveFrame = _liveFrameProvider();
            _hasLiveValues = liveFrame != null;

            if (_hasLiveValues)
            {
                _liveValues[0] = liveFrame.P1;
                _liveValues[1] = liveFrame.P2;
                _liveValues[2] = liveFrame.P3;
                _liveValues[3] = liveFrame.P4;
                _liveValues[4] = liveFrame.P5;
                _liveValues[5] = liveFrame.P6;
            }
            else
            {
                for (int i = 0; i < _liveValues.Length; i++)
                {
                    _liveValues[i] = double.NaN;
                }
            }

            RefreshLiveValueLabels();
            RefreshCalibratedValues();

        }

        private void RefreshLiveValueLabels()
        {
            for (int i = 0; i < _liveLabels.Length; i++)
            {
                if (_liveLabels[i] != null)
                {
                    _liveLabels[i].Text = GetLiveValueText(i);
                }
            }
        }

        private void RefreshCalibratedValues()
        {
            for (int i = 0; i < _calibratedLabels.Length; i++)
            {
                if (_calibratedLabels[i] == null)
                {
                    continue;
                }

                if (!HasValidLiveValue(i))
                {
                    _calibratedLabels[i].Text = "-";
                    continue;
                }

                double offset;
                if (!TryGetOffsetValue(i, out offset))
                {
                    _calibratedLabels[i].Text = "-";
                    continue;
                }

                double calibrated = _liveValues[i] + offset;
                _calibratedLabels[i].Text = calibrated.ToString("0.000");
            }
        }

        private void AddHeaderLabel(string text, int left, int top, int width)
        {
            Label label = AddCellLabel(text, left, top, width, Color.White, ContentAlignment.MiddleCenter);
            label.BackColor = Color.FromArgb(8, 28, 42);
        }

        private Label AddValueLabel(string text, int left, int top, int width, Color color)
        {
            Label label = new Label
            {
                AutoSize = false,
                Location = new Point(left, top),
                Size = new Size(width, 29),
                Text = text,
                ForeColor = color,
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleCenter
            };

            Controls.Add(label);
            return label;
        }

        private Label AddCellLabel(string text, int left, int top, int width, Color color, ContentAlignment alignment)
        {
            Label label = new Label
            {
                AutoSize = false,
                Location = new Point(left, top),
                Size = new Size(width, 44),
                BorderStyle = BorderStyle.FixedSingle,
                Text = text,
                ForeColor = color,
                BackColor = Color.FromArgb(4, 18, 28),
                TextAlign = alignment
            };

            Controls.Add(label);
            return label;
        }

        private string FormatOffset(double value)
        {
            return Math.Round(value, 3).ToString("0.000", CultureInfo.InvariantCulture);
        }

        private double GetOffsetValue(int index)
        {
            double value;
            return TryGetOffsetValue(index, out value) ? value : 0.0;
        }

        private bool TryGetOffsetValue(int index, out double value)
        {
            value = 0.0;

            if (index < 0 || index >= _offsetInputs.Length || _offsetInputs[index] == null)
            {
                return false;
            }

            string text = _offsetInputs[index].Text.Trim();
            bool parsed = double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out value)
                || double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value);

            return parsed && value >= -999.999 && value <= 999.999;
        }

        private void NormalizeOffsetInput(TextBox input)
        {
            int index = Array.IndexOf(_offsetInputs, input);
            double value;

            if (TryGetOffsetValue(index, out value))
            {
                input.Text = FormatOffset(value);
            }
        }

        private void AdjustOffsetInput(int index, double delta)
        {
            if (index < 0 || index >= _offsetInputs.Length || _offsetInputs[index] == null)
            {
                return;
            }

            double value;
            if (!TryGetOffsetValue(index, out value))
            {
                value = 0.0;
            }

            value = Math.Max(-999.999, Math.Min(999.999, value + delta));
            _offsetInputs[index].Text = FormatOffset(value);
            _offsetInputs[index].SelectionStart = _offsetInputs[index].Text.Length;
        }

        private void StartOffsetRepeat(int index, double delta)
        {
            _repeatOffsetIndex = index;
            _repeatOffsetDelta = delta;
            AdjustOffsetInput(index, delta);
            _offsetRepeatTimer.Start();
        }

        private void StopOffsetRepeat()
        {
            _offsetRepeatTimer.Stop();
            _repeatOffsetIndex = -1;
            _repeatOffsetDelta = 0.0;
        }

        private string GetLiveValueText(int index)
        {
            return HasValidLiveValue(index) ? _liveValues[index].ToString("0.000") : "-";
        }

        private bool HasAnyValidLiveValue()
        {
            for (int i = 0; i < _liveValues.Length; i++)
            {
                if (HasValidLiveValue(i))
                {
                    return true;
                }
            }

            return false;
        }

        private bool HasValidLiveValue(int index)
        {
            return _hasLiveValues
                && index >= 0
                && index < _liveValues.Length
                && !double.IsNaN(_liveValues[index])
                && !double.IsInfinity(_liveValues[index]);
        }
    }
}

