using System;
using System.IO.Ports;
using System.Linq;
using System.Windows.Forms;

namespace BaumerSetting.Dialogs
{
    public partial class DialogSetting : Form
    {
        public DialogSetting(SerialConnectionSettings settings)
        {
            InitializeComponent();
            ConnectionSettings = settings;
            LoadPorts();
            LoadOptions();
            BindSettings(settings);
        }

        public SerialConnectionSettings ConnectionSettings { get; private set; }

        private void btnRefresh_Click(object sender, EventArgs e)
        {
            string selectedPort = cbPort.Text;
            LoadPorts();
            cbPort.Text = selectedPort;
        }

        private void btnOk_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(cbPort.Text))
            {
                MessageBox.Show("Select a COM port first.", "Settings",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            ConnectionSettings = new SerialConnectionSettings
            {
                PortName = cbPort.Text,
                BaudRate = int.Parse(cbBaudRate.Text),
                DataBits = int.Parse(cbDataBits.Text),
                Parity = (Parity)Enum.Parse(typeof(Parity), cbParity.Text),
                StopBits = (StopBits)Enum.Parse(typeof(StopBits), cbStopBits.Text),
                SlaveId = Convert.ToByte(numSlaveId.Value)
            };

            DialogResult = DialogResult.OK;
            Close();
        }

        private void LoadPorts()
        {
            cbPort.Items.Clear();
            cbPort.Items.AddRange(SerialPort.GetPortNames().OrderBy(port => port).ToArray());

            if (cbPort.Items.Count > 0 && string.IsNullOrWhiteSpace(cbPort.Text))
                cbPort.SelectedIndex = 0;
        }

        private void LoadOptions()
        {
            cbBaudRate.Items.AddRange(new object[] { "9600", "19200", "38400", "57600", "115200" });
            cbDataBits.Items.AddRange(new object[] { "7", "8" });
            cbParity.Items.AddRange(Enum.GetNames(typeof(Parity)));
            cbStopBits.Items.AddRange(new object[] { StopBits.One.ToString(), StopBits.Two.ToString() });
        }

        private void BindSettings(SerialConnectionSettings settings)
        {
            cbPort.Text = settings.PortName;
            cbBaudRate.Text = settings.BaudRate.ToString();
            cbDataBits.Text = settings.DataBits.ToString();
            cbParity.Text = settings.Parity.ToString();
            cbStopBits.Text = settings.StopBits.ToString();
            numSlaveId.Value = settings.SlaveId;
        }
    }

    public class SerialConnectionSettings
    {
        public string PortName { get; set; }
        public int BaudRate { get; set; }
        public int DataBits { get; set; }
        public Parity Parity { get; set; }
        public StopBits StopBits { get; set; }
        public byte SlaveId { get; set; }

        public static SerialConnectionSettings CreateDefault()
        {
            return new SerialConnectionSettings
            {
                PortName = SerialPort.GetPortNames().OrderBy(port => port).FirstOrDefault(),
                BaudRate = 57600,
                DataBits = 8,
                Parity = Parity.Even,
                StopBits = StopBits.One,
                SlaveId = 1
            };
        }
    }
}
