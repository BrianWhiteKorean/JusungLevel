using System;
using System.Drawing;
using System.IO.Ports;
using System.Linq;
using System.Windows.Forms;

namespace LevelSimulator
{
    public class FormSerialSettings : Form
    {
        private readonly ComboBox cboPortName;
        private readonly ComboBox cboBaudRate;
        private readonly Button btnOk;
        private readonly Button btnCancel;

        public FormSerialSettings(string portName, int baudRate, bool isConnected)
        {
            Text = "통신 설정";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(300, 145);
            Font = new Font("맑은 고딕", 9F, FontStyle.Regular, GraphicsUnit.Point, 129);

            var lblPortName = new Label
            {
                AutoSize = true,
                Location = new Point(20, 24),
                Text = "통신포트"
            };

            cboPortName = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(100, 20),
                Size = new Size(170, 23),
                Enabled = !isConnected
            };

            var lblBaudRate = new Label
            {
                AutoSize = true,
                Location = new Point(20, 59),
                Text = "BaudRate"
            };

            cboBaudRate = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(100, 55),
                Size = new Size(170, 23),
                Enabled = !isConnected
            };

            btnOk = new Button
            {
                DialogResult = DialogResult.OK,
                Location = new Point(114, 103),
                Size = new Size(75, 28),
                Text = isConnected ? "중지" : "열기"
            };

            btnCancel = new Button
            {
                DialogResult = DialogResult.Cancel,
                Location = new Point(195, 103),
                Size = new Size(75, 28),
                Text = "닫기"
            };

            AcceptButton = btnOk;
            CancelButton = btnCancel;
            Controls.AddRange(new Control[] { lblPortName, cboPortName, lblBaudRate, cboBaudRate, btnOk, btnCancel });

            LoadPorts(portName);
            LoadBaudRates(baudRate);
        }

        public string PortName
        {
            get { return Convert.ToString(cboPortName.SelectedItem); }
        }

        public int BaudRate
        {
            get { return Convert.ToInt32(cboBaudRate.SelectedItem); }
        }

        private void LoadPorts(string selectedPortName)
        {
            string[] portNames = SerialPort.GetPortNames()
                .OrderBy(port => port)
                .ToArray();

            if (portNames.Length == 0)
            {
                cboPortName.Items.Add(selectedPortName);
            }
            else
            {
                cboPortName.Items.AddRange(portNames);
            }

            if (!string.IsNullOrWhiteSpace(selectedPortName) && cboPortName.Items.Contains(selectedPortName))
            {
                cboPortName.SelectedItem = selectedPortName;
            }
            else if (cboPortName.Items.Count > 0)
            {
                cboPortName.SelectedIndex = 0;
            }
        }

        private void LoadBaudRates(int selectedBaudRate)
        {
            int[] baudRates = { 9600, 19200, 38400, 57600, 115200 };
            cboBaudRate.Items.AddRange(baudRates.Cast<object>().ToArray());

            if (baudRates.Contains(selectedBaudRate))
            {
                cboBaudRate.SelectedItem = selectedBaudRate;
            }
            else
            {
                cboBaudRate.Items.Add(selectedBaudRate);
                cboBaudRate.SelectedItem = selectedBaudRate;
            }
        }
    }
}
