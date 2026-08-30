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
        private readonly TextBox[] _offsetInputs = new TextBox[4];
        private readonly Label[] _liveLabels = new Label[4];
        private readonly Label[] _calibratedLabels = new Label[4];
        private int _repeatOffsetIndex = -1;
        private double _repeatOffsetDelta;
        private Button _captureButton;

        public double P1Offset { get { return GetOffsetValue(0); } }
        public double P2Offset { get { return GetOffsetValue(1); } }
        public double P3Offset { get { return GetOffsetValue(2); } }
        public double P4Offset { get { return GetOffsetValue(3); } }

        public FormZeroCalibrationSettings(SerialSensorFrame liveFrame, bool hasLiveValues, ZeroCalibrationModule calibration, Func<SerialSensorFrame> liveFrameProvider)
        {
            _hasLiveValues = hasLiveValues;
            _liveFrameProvider = liveFrameProvider;
            _liveValues = new[]
            {
                hasLiveValues ? liveFrame.P1 : 0.0,
                hasLiveValues ? liveFrame.P2 : 0.0,
                hasLiveValues ? liveFrame.P3 : 0.0,
                hasLiveValues ? liveFrame.P4 : 0.0
            };

            Text = "Zero Calibration";
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.Fixed3D;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(620, 490);
            BackColor = Color.FromArgb(4, 18, 28);
            ForeColor = Color.White;
            Font = CreateDialogFont(9F);

            BuildHeader();
            BuildGrid(calibration);
            BuildCommandArea();

            KeyPreview = true;
            KeyDown += FormZeroCalibrationSettings_KeyDown;
            Paint += FormZeroCalibrationSettings_Paint;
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

        private void FormZeroCalibrationSettings_Paint(object sender, PaintEventArgs e)
        {
            using (Pen outerPen = new Pen(Color.FromArgb(210, 230, 240), 2))
            using (Pen innerPen = new Pen(Color.FromArgb(0, 180, 255), 1))
            {
                Rectangle outerRect = new Rectangle(0, 0, ClientSize.Width - 1, ClientSize.Height - 1);
                Rectangle innerRect = new Rectangle(3, 3, ClientSize.Width - 7, ClientSize.Height - 7);

                e.Graphics.DrawRectangle(outerPen, outerRect);
                e.Graphics.DrawRectangle(innerPen, innerRect);
            }
        }

        private void BuildHeader()
        {
            Panel panel = new Panel
            {
                Location = new Point(14, 14),
                Size = new Size(592, 62),
                BackColor = Color.FromArgb(8, 28, 42),
                BorderStyle = BorderStyle.FixedSingle
            };

            Label info = new Label
            {
                AutoSize = false,
                Location = new Point(18, 10),
                Size = new Size(555, 42),
                Text = "Live 값을 기준으로 [Capture Zero]를 누르면 0점 보정값을 계산합니다.",
                ForeColor = Color.White
            };

            panel.Controls.Add(info);
            Controls.Add(panel);
        }

        private void BuildGrid(ZeroCalibrationModule calibration)
        {
            string[] channels =
            {
                "P1 (Left-Front)",
                "P2 (Right-Front)",
                "P3 (Right-Rear)",
                "P4 (Left-Rear)"
            };

            double[] offsets =
            {
                calibration.P1Offset,
                calibration.P2Offset,
                calibration.P3Offset,
                calibration.P4Offset
            };

            int left = 14;
            int top = 86;
            int rowHeight = 44;

            AddHeaderLabel("Channel", left, top, 112);
            AddHeaderLabel("Live (mm)", left + 112, top, 94);
            AddHeaderLabel("Zero Offset (mm)", left + 206, top, 112);
            AddHeaderLabel("Calibrated (mm)", left + 318, top, 94);

            for (int i = 0; i < 4; i++)
            {
                int rowTop = top + 52 + (i * rowHeight);

                AddCellLabel(channels[i], left, rowTop, 112, Color.White, ContentAlignment.MiddleLeft);
                _liveLabels[i] = AddCellLabel(GetLiveValueText(i), left + 112, rowTop, 94, Color.FromArgb(95, 215, 35), ContentAlignment.MiddleCenter);

                TextBox offsetInput = new TextBox
                {
                    Location = new Point(left + 214, rowTop + 8),
                    Size = new Size(68, 24),
                    Text = FormatOffset(offsets[i]),
                    TextAlign = HorizontalAlignment.Left
                };
                offsetInput.TextChanged += delegate { RefreshCalibratedValues(); };
                offsetInput.Leave += delegate(object sender, EventArgs e)
                {
                    NormalizeOffsetInput((TextBox)sender);
                };
                _offsetInputs[i] = offsetInput;
                Controls.Add(offsetInput);

                AddOffsetSpinButtons(i, left + 284, rowTop + 8);

                Label calibrated = AddCellLabel("0.000", left + 318, rowTop, 94, Color.FromArgb(0, 180, 255), ContentAlignment.MiddleCenter);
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
                Size = new Size(22, 12),
                Text = string.Empty,
                BackColor = Color.FromArgb(230, 235, 238),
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
            Label formula = new Label
            {
                AutoSize = false,
                Location = new Point(14, 342),
                Size = new Size(244, 70),
                BorderStyle = BorderStyle.FixedSingle,
                ForeColor = Color.FromArgb(0, 180, 255),
                Text = "Calibrated = Live + Offset\r\n\r\nCapture Zero: Offset = -Live"
            };
            Controls.Add(formula);

            _captureButton = new Button
            {
                Location = new Point(270, 342),
                Size = new Size(174, 70),
                Text = "Capture Zero\r\n현재 값을 0점으로 보정",
                BackColor = Color.FromArgb(0, 86, 180),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Enabled = HasAnyValidLiveValue()
            };
            _captureButton.Click += delegate { CaptureZero(); };
            Controls.Add(_captureButton);

            Button resetButton = new Button
            {
                Location = new Point(452, 342),
                Size = new Size(154, 70),
                Text = "Reset\r\nOffset 초기화 (0)",
                BackColor = Color.FromArgb(38, 48, 56),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            resetButton.Click += delegate { ResetOffsets(); };
            Controls.Add(resetButton);

            Button saveButton = new Button
            {
                DialogResult = DialogResult.OK,
                Location = new Point(346, 430),
                Size = Properties.Resources.Save.Size,
                Text = string.Empty,
                BackgroundImage = Properties.Resources.Save,
                BackgroundImageLayout = ImageLayout.Stretch,
                FlatStyle = FlatStyle.Flat
            };
            saveButton.FlatAppearance.BorderSize = 0;
            saveButton.FlatAppearance.MouseDownBackColor = Color.Transparent;
            saveButton.FlatAppearance.MouseOverBackColor = Color.Transparent;

            Button cancelButton = new Button
            {
                DialogResult = DialogResult.Cancel,
                Location = new Point(500, 430),
                Size = Properties.Resources.Cancel.Size,
                Text = string.Empty,
                BackgroundImage = Properties.Resources.Cancel,
                BackgroundImageLayout = ImageLayout.Stretch,
                FlatStyle = FlatStyle.Flat
            };
            cancelButton.FlatAppearance.BorderSize = 0;
            cancelButton.FlatAppearance.MouseDownBackColor = Color.Transparent;
            cancelButton.FlatAppearance.MouseOverBackColor = Color.Transparent;

            Controls.Add(saveButton);
            Controls.Add(cancelButton);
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

            if (_captureButton != null)
            {
                _captureButton.Enabled = HasAnyValidLiveValue();
            }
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

