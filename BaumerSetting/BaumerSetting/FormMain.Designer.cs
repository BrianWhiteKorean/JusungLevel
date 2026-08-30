namespace BaumerSetting
{
    partial class FormMain
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            this.lblPort = new System.Windows.Forms.Label();
            this.cbPort = new System.Windows.Forms.ComboBox();
            this.lblBaud = new System.Windows.Forms.Label();
            this.cbBaud = new System.Windows.Forms.ComboBox();
            this.btnOpen = new System.Windows.Forms.Button();
            this.lblCurrentSlaveId = new System.Windows.Forms.Label();
            this.txtCurrentSlaveId = new System.Windows.Forms.TextBox();
            this.lblSlaveId = new System.Windows.Forms.Label();
            this.cbNewSlaveId = new System.Windows.Forms.ComboBox();
            this.btnChangeSlaveId = new System.Windows.Forms.Button();
            this.lblDistance = new System.Windows.Forms.Label();
            this.txtDistance = new System.Windows.Forms.TextBox();
            this.btnStartRead = new System.Windows.Forms.Button();
            this.SuspendLayout();
            // 
            // lblPort
            // 
            this.lblPort.AutoSize = true;
            this.lblPort.Location = new System.Drawing.Point(31, 18);
            this.lblPort.Name = "lblPort";
            this.lblPort.Size = new System.Drawing.Size(36, 15);
            this.lblPort.TabIndex = 0;
            this.lblPort.Text = "PORT";
            // 
            // cbPort
            // 
            this.cbPort.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cbPort.FormattingEnabled = true;
            this.cbPort.Location = new System.Drawing.Point(32, 41);
            this.cbPort.Name = "cbPort";
            this.cbPort.Size = new System.Drawing.Size(95, 23);
            this.cbPort.TabIndex = 1;
            // 
            // lblBaud
            // 
            this.lblBaud.AutoSize = true;
            this.lblBaud.Location = new System.Drawing.Point(136, 18);
            this.lblBaud.Name = "lblBaud";
            this.lblBaud.Size = new System.Drawing.Size(39, 15);
            this.lblBaud.TabIndex = 2;
            this.lblBaud.Text = "BAUD";
            // 
            // cbBaud
            // 
            this.cbBaud.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cbBaud.FormattingEnabled = true;
            this.cbBaud.Location = new System.Drawing.Point(139, 41);
            this.cbBaud.Name = "cbBaud";
            this.cbBaud.Size = new System.Drawing.Size(95, 23);
            this.cbBaud.TabIndex = 3;
            // 
            // btnOpen
            // 
            this.btnOpen.Location = new System.Drawing.Point(243, 40);
            this.btnOpen.Name = "btnOpen";
            this.btnOpen.Size = new System.Drawing.Size(84, 25);
            this.btnOpen.TabIndex = 4;
            this.btnOpen.Text = "Open";
            this.btnOpen.UseVisualStyleBackColor = true;
            this.btnOpen.Click += new System.EventHandler(this.btnOpen_Click);
            // 
            // lblCurrentSlaveId
            // 
            this.lblCurrentSlaveId.AutoSize = true;
            this.lblCurrentSlaveId.Font = new System.Drawing.Font("맑은 고딕", 8F);
            this.lblCurrentSlaveId.Location = new System.Drawing.Point(31, 102);
            this.lblCurrentSlaveId.Name = "lblCurrentSlaveId";
            this.lblCurrentSlaveId.Size = new System.Drawing.Size(89, 13);
            this.lblCurrentSlaveId.TabIndex = 5;
            this.lblCurrentSlaveId.Text = "Current Slave ID";
            // 
            // txtCurrentSlaveId
            // 
            this.txtCurrentSlaveId.Enabled = false;
            this.txtCurrentSlaveId.Location = new System.Drawing.Point(32, 127);
            this.txtCurrentSlaveId.Name = "txtCurrentSlaveId";
            this.txtCurrentSlaveId.Size = new System.Drawing.Size(94, 23);
            this.txtCurrentSlaveId.TabIndex = 6;
            this.txtCurrentSlaveId.Text = "1";
            this.txtCurrentSlaveId.TextAlign = System.Windows.Forms.HorizontalAlignment.Center;
            // 
            // lblSlaveId
            // 
            this.lblSlaveId.AutoSize = true;
            this.lblSlaveId.Location = new System.Drawing.Point(136, 100);
            this.lblSlaveId.Name = "lblSlaveId";
            this.lblSlaveId.Size = new System.Drawing.Size(51, 15);
            this.lblSlaveId.TabIndex = 7;
            this.lblSlaveId.Text = "Slave ID";
            // 
            // cbNewSlaveId
            // 
            this.cbNewSlaveId.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cbNewSlaveId.FormattingEnabled = true;
            this.cbNewSlaveId.Location = new System.Drawing.Point(139, 127);
            this.cbNewSlaveId.Name = "cbNewSlaveId";
            this.cbNewSlaveId.Size = new System.Drawing.Size(94, 23);
            this.cbNewSlaveId.TabIndex = 8;
            // 
            // btnChangeSlaveId
            // 
            this.btnChangeSlaveId.Location = new System.Drawing.Point(243, 127);
            this.btnChangeSlaveId.Name = "btnChangeSlaveId";
            this.btnChangeSlaveId.Size = new System.Drawing.Size(84, 25);
            this.btnChangeSlaveId.TabIndex = 9;
            this.btnChangeSlaveId.Text = "Change";
            this.btnChangeSlaveId.UseVisualStyleBackColor = true;
            this.btnChangeSlaveId.Click += new System.EventHandler(this.btnChangeSlaveId_Click);
            // 
            // lblDistance
            // 
            this.lblDistance.AutoSize = true;
            this.lblDistance.Location = new System.Drawing.Point(31, 176);
            this.lblDistance.Name = "lblDistance";
            this.lblDistance.Size = new System.Drawing.Size(53, 15);
            this.lblDistance.TabIndex = 10;
            this.lblDistance.Text = "Distance";
            // 
            // txtDistance
            // 
            this.txtDistance.Location = new System.Drawing.Point(32, 197);
            this.txtDistance.Name = "txtDistance";
            this.txtDistance.ReadOnly = true;
            this.txtDistance.Size = new System.Drawing.Size(94, 23);
            this.txtDistance.TabIndex = 11;
            this.txtDistance.Text = "NaN";
            this.txtDistance.TextAlign = System.Windows.Forms.HorizontalAlignment.Center;
            // 
            // btnStartRead
            // 
            this.btnStartRead.Location = new System.Drawing.Point(139, 197);
            this.btnStartRead.Name = "btnStartRead";
            this.btnStartRead.Size = new System.Drawing.Size(112, 25);
            this.btnStartRead.TabIndex = 12;
            this.btnStartRead.Text = "Start Read";
            this.btnStartRead.UseVisualStyleBackColor = true;
            this.btnStartRead.Click += new System.EventHandler(this.btnStartRead_Click);
            // 
            // FormMain
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(384, 261);
            this.Controls.Add(this.btnStartRead);
            this.Controls.Add(this.txtDistance);
            this.Controls.Add(this.lblDistance);
            this.Controls.Add(this.btnChangeSlaveId);
            this.Controls.Add(this.cbNewSlaveId);
            this.Controls.Add(this.lblSlaveId);
            this.Controls.Add(this.txtCurrentSlaveId);
            this.Controls.Add(this.lblCurrentSlaveId);
            this.Controls.Add(this.btnOpen);
            this.Controls.Add(this.cbBaud);
            this.Controls.Add(this.lblBaud);
            this.Controls.Add(this.cbPort);
            this.Controls.Add(this.lblPort);
            this.Font = new System.Drawing.Font("맑은 고딕", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(129)));
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.Name = "FormMain";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "Baumer Setting";
            this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.FormMain_FormClosing);
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.Label lblPort;
        private System.Windows.Forms.ComboBox cbPort;
        private System.Windows.Forms.Label lblBaud;
        private System.Windows.Forms.ComboBox cbBaud;
        private System.Windows.Forms.Button btnOpen;
        private System.Windows.Forms.Label lblCurrentSlaveId;
        private System.Windows.Forms.TextBox txtCurrentSlaveId;
        private System.Windows.Forms.Label lblSlaveId;
        private System.Windows.Forms.ComboBox cbNewSlaveId;
        private System.Windows.Forms.Button btnChangeSlaveId;
        private System.Windows.Forms.Label lblDistance;
        private System.Windows.Forms.TextBox txtDistance;
        private System.Windows.Forms.Button btnStartRead;
    }
}

