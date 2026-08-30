using JusungLevel_V2.Classes;
using System;
using System.Drawing;
using System.IO.Ports;
using System.Linq;
using System.Windows.Forms;

namespace JusungLevel_V2
{
    public class FormSerialSettings : Form
    {
        private readonly ComboBox cboSensorType;
        private readonly ComboBox cboPortName;
        private readonly ComboBox cboBaudRate;

        public FormSerialSettings(SensorType sensorType, string portName, int baudRate, bool isConnected)
        {
            Text = "Communication Settings";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(300, 180);
            Font = new Font("Malgun Gothic", 9F, FontStyle.Regular, GraphicsUnit.Point, 129);

            var lblSensorType = new Label
            {
                AutoSize = true,
                Location = new Point(20, 24),
                Text = "Sensor"
            };

            cboSensorType = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(100, 20),
                Size = new Size(170, 23),
                Enabled = !isConnected
            };

            var lblPortName = new Label
            {
                AutoSize = true,
                Location = new Point(20, 59),
                Text = "Port"
            };

            cboPortName = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(100, 55),
                Size = new Size(170, 23),
                Enabled = !isConnected
            };

            var lblBaudRate = new Label
            {
                AutoSize = true,
                Location = new Point(20, 94),
                Text = "BaudRate"
            };

            cboBaudRate = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(100, 90),
                Size = new Size(170, 23),
                Enabled = !isConnected
            };

            var btnOk = new Button
            {
                DialogResult = DialogResult.OK,
                Location = new Point(114, 138),
                Size = new Size(75, 28),
                Text = isConnected ? "Close" : "Open"
            };

            var btnCancel = new Button
            {
                DialogResult = DialogResult.Cancel,
                Location = new Point(195, 138),
                Size = new Size(75, 28),
                Text = "Cancel"
            };

            AcceptButton = btnOk;
            CancelButton = btnCancel;
            Controls.AddRange(new Control[] { lblSensorType, cboSensorType, lblPortName, cboPortName, lblBaudRate, cboBaudRate, btnOk, btnCancel });

            LoadSensorTypes(sensorType);
            LoadPorts(portName);
            LoadBaudRates(baudRate);
            cboSensorType.SelectedIndexChanged += cboSensorType_SelectedIndexChanged;
            ApplySensorTypeDefaults();
        }

        public SensorType SensorType
        {
            get { return (SensorType)cboSensorType.SelectedItem; }
        }

        public string PortName
        {
            get { return Convert.ToString(cboPortName.SelectedItem); }
        }

        public int BaudRate
        {
            get { return Convert.ToInt32(cboBaudRate.SelectedItem); }
        }

        private void LoadSensorTypes(SensorType selectedSensorType)
        {
            cboSensorType.Items.Add(SensorType.Baumer);
            cboSensorType.Items.Add(SensorType.Simulator);
            cboSensorType.SelectedItem = selectedSensorType;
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

        private void cboSensorType_SelectedIndexChanged(object sender, EventArgs e)
        {
            ApplySensorTypeDefaults();
        }

        private void ApplySensorTypeDefaults()
        {
            if (SensorType == SensorType.Baumer && cboBaudRate.Items.Contains(57600))
            {
                cboBaudRate.SelectedItem = 57600;
            }
        }
    }
}


