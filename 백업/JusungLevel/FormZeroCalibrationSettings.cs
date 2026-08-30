using System;
using System.Drawing;
using System.Windows.Forms;
using JusungLevel.Classes;

namespace JusungLevel
{
    public class FormZeroCalibrationSettings : Form
    {
        private readonly bool _hasLiveValues;
        private readonly double[] _liveValues;
        private readonly NumericUpDown[] _offsetInputs = new NumericUpDown[4];
        private readonly Label[] _calibratedLabels = new Label[4];

        public double P1Offset { get { return Convert.ToDouble(_offsetInputs[0].Value); } }
        public double P2Offset { get { return Convert.ToDouble(_offsetInputs[1].Value); } }
        public double P3Offset { get { return Convert.ToDouble(_offsetInputs[2].Value); } }
        public double P4Offset { get { return Convert.ToDouble(_offsetInputs[3].Value); } }

        public FormZeroCalibrationSettings(SerialSensorFrame liveFrame, bool hasLiveValues, ZeroCalibrationModule calibration)
        {
            _hasLiveValues = hasLiveValues;
            _liveValues = new[]
            {
                hasLiveValues ? liveFrame.P1 : 0.0,
                hasLiveValues ? liveFrame.P2 : 0.0,
                hasLiveValues ? liveFrame.P3 : 0.0,
                hasLiveValues ? liveFrame.P4 : 0.0
            };

            Text = "Zero Calibration";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(620, 490);
            BackColor = Color.FromArgb(4, 18, 28);
            ForeColor = Color.White;
            Font = new Font("Malgun Gothic", 9F, FontStyle.Regular, GraphicsUnit.Point, 129);

            BuildHeader();
            BuildGrid(calibration);
            BuildCommandArea();

            RefreshCalibratedValues();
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
                Text = "Live 값을 기준으로 [Capture Zero]를 누르면 0점 보정값을 계산합니다.\r\n필요 시 Fine Adjustment로 미세 조정할 수 있습니다.",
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
                "P3 (Left-Rear)",
                "P4 (Right-Rear)"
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
            AddHeaderLabel("Fine Adjustment (mm)", left + 318, top, 194);
            AddHeaderLabel("Calibrated (mm)", left + 512, top, 94);

            for (int i = 0; i < 4; i++)
            {
                int rowTop = top + 52 + (i * rowHeight);

                AddCellLabel(channels[i], left, rowTop, 112, Color.White, ContentAlignment.MiddleLeft);
                AddCellLabel(_hasLiveValues ? _liveValues[i].ToString("0.000") : "-", left + 112, rowTop, 94, Color.FromArgb(95, 215, 35), ContentAlignment.MiddleCenter);

                NumericUpDown offsetInput = new NumericUpDown
                {
                    Location = new Point(left + 214, rowTop + 8),
                    Size = new Size(92, 24),
                    DecimalPlaces = 3,
                    Increment = 0.001M,
                    Minimum = -999.999M,
                    Maximum = 999.999M,
                    Value = ToDecimal(offsets[i])
                };
                offsetInput.ValueChanged += delegate { RefreshCalibratedValues(); };
                _offsetInputs[i] = offsetInput;
                Controls.Add(offsetInput);

                AddFineButton(i, "-0.01", -0.01M, left + 326, rowTop + 8);
                AddFineButton(i, "-0.001", -0.001M, left + 372, rowTop + 8);
                AddFineButton(i, "+0.001", 0.001M, left + 426, rowTop + 8);
                AddFineButton(i, "+0.01", 0.01M, left + 480, rowTop + 8);

                Label calibrated = AddCellLabel("0.000", left + 512, rowTop, 94, Color.FromArgb(0, 180, 255), ContentAlignment.MiddleCenter);
                _calibratedLabels[i] = calibrated;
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

            Button captureButton = new Button
            {
                Location = new Point(270, 342),
                Size = new Size(174, 70),
                Text = "Capture Zero\r\n현재 값을 0점으로 보정",
                BackColor = Color.FromArgb(0, 86, 180),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Enabled = _hasLiveValues
            };
            captureButton.Click += delegate { CaptureZero(); };
            Controls.Add(captureButton);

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
                Size = new Size(144, 42),
                Text = "Save",
                BackColor = Color.FromArgb(45, 130, 26),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };

            Button cancelButton = new Button
            {
                DialogResult = DialogResult.Cancel,
                Location = new Point(500, 430),
                Size = new Size(106, 42),
                Text = "Cancel",
                BackColor = Color.FromArgb(38, 48, 56),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };

            AcceptButton = saveButton;
            CancelButton = cancelButton;
            Controls.Add(saveButton);
            Controls.Add(cancelButton);
        }

        private void CaptureZero()
        {
            for (int i = 0; i < _offsetInputs.Length; i++)
            {
                _offsetInputs[i].Value = ToDecimal(-_liveValues[i]);
            }

            RefreshCalibratedValues();
        }

        private void ResetOffsets()
        {
            foreach (NumericUpDown input in _offsetInputs)
            {
                input.Value = 0M;
            }

            RefreshCalibratedValues();
        }

        private void AddFineButton(int index, string text, decimal delta, int left, int top)
        {
            Button button = new Button
            {
                Location = new Point(left, top),
                Size = new Size(45, 24),
                Text = text,
                BackColor = Color.FromArgb(38, 48, 56),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };

            button.Click += delegate
            {
                NumericUpDown input = _offsetInputs[index];
                decimal nextValue = input.Value + delta;

                if (nextValue < input.Minimum)
                {
                    nextValue = input.Minimum;
                }
                else if (nextValue > input.Maximum)
                {
                    nextValue = input.Maximum;
                }

                input.Value = nextValue;
            };

            Controls.Add(button);
        }

        private void RefreshCalibratedValues()
        {
            for (int i = 0; i < _calibratedLabels.Length; i++)
            {
                if (_calibratedLabels[i] == null)
                {
                    continue;
                }

                if (!_hasLiveValues)
                {
                    _calibratedLabels[i].Text = "-";
                    continue;
                }

                double calibrated = _liveValues[i] + Convert.ToDouble(_offsetInputs[i].Value);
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

        private decimal ToDecimal(double value)
        {
            return Convert.ToDecimal(Math.Round(value, 3));
        }
    }
}
