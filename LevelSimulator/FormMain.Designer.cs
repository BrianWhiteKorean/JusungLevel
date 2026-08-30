namespace LevelSimulator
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
            this.panelRoot = new System.Windows.Forms.Panel();
            this.groupTxPreview = new System.Windows.Forms.GroupBox();
            this.numTxInterval = new System.Windows.Forms.NumericUpDown();
            this.lblTxIntervalUnit = new System.Windows.Forms.Label();
            this.lblTxInterval = new System.Windows.Forms.Label();
            this.txtTxPreview = new System.Windows.Forms.TextBox();
            this.groupAdjustment = new System.Windows.Forms.GroupBox();
            this.tableAdjustments = new System.Windows.Forms.TableLayoutPanel();
            this.panelHeader = new System.Windows.Forms.Panel();
            this.lblConnection = new System.Windows.Forms.Label();
            this.btnSerialSettings = new System.Windows.Forms.Button();
            this.lblTitle = new System.Windows.Forms.Label();
            this.lblStatus = new System.Windows.Forms.Label();
            this.panelRoot.SuspendLayout();
            this.groupTxPreview.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.numTxInterval)).BeginInit();
            this.groupAdjustment.SuspendLayout();
            this.panelHeader.SuspendLayout();
            this.SuspendLayout();
            // 
            // panelRoot
            // 
            this.panelRoot.BackColor = System.Drawing.Color.White;
            this.panelRoot.Controls.Add(this.groupAdjustment);
            this.panelRoot.Controls.Add(this.groupTxPreview);
            this.panelRoot.Controls.Add(this.panelHeader);
            this.panelRoot.Dock = System.Windows.Forms.DockStyle.Fill;
            this.panelRoot.Location = new System.Drawing.Point(0, 0);
            this.panelRoot.Name = "panelRoot";
            this.panelRoot.Padding = new System.Windows.Forms.Padding(10);
            this.panelRoot.Size = new System.Drawing.Size(1040, 573);
            this.panelRoot.TabIndex = 0;
            // 
            // groupTxPreview
            // 
            this.groupTxPreview.Controls.Add(this.numTxInterval);
            this.groupTxPreview.Controls.Add(this.lblTxIntervalUnit);
            this.groupTxPreview.Controls.Add(this.lblTxInterval);
            this.groupTxPreview.Controls.Add(this.txtTxPreview);
            this.groupTxPreview.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.groupTxPreview.Font = new System.Drawing.Font("맑은 고딕", 10F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(129)));
            this.groupTxPreview.Location = new System.Drawing.Point(10, 415);
            this.groupTxPreview.Name = "groupTxPreview";
            this.groupTxPreview.Padding = new System.Windows.Forms.Padding(12, 28, 12, 12);
            this.groupTxPreview.Size = new System.Drawing.Size(1020, 148);
            this.groupTxPreview.TabIndex = 2;
            this.groupTxPreview.TabStop = false;
            this.groupTxPreview.Text = "전송 데이터 미리보기 (TX Data Preview)";
            // 
            // numTxInterval
            // 
            this.numTxInterval.Font = new System.Drawing.Font("맑은 고딕", 10F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(129)));
            this.numTxInterval.Increment = new decimal(new int[] {
            10,
            0,
            0,
            0});
            this.numTxInterval.Location = new System.Drawing.Point(194, 99);
            this.numTxInterval.Maximum = new decimal(new int[] {
            60000,
            0,
            0,
            0});
            this.numTxInterval.Minimum = new decimal(new int[] {
            10,
            0,
            0,
            0});
            this.numTxInterval.Name = "numTxInterval";
            this.numTxInterval.Size = new System.Drawing.Size(113, 25);
            this.numTxInterval.TabIndex = 3;
            this.numTxInterval.TextAlign = System.Windows.Forms.HorizontalAlignment.Right;
            this.numTxInterval.Value = new decimal(new int[] {
            100,
            0,
            0,
            0});
            this.numTxInterval.ValueChanged += new System.EventHandler(this.NumTxInterval_ValueChanged);
            // 
            // lblTxIntervalUnit
            // 
            this.lblTxIntervalUnit.AutoSize = true;
            this.lblTxIntervalUnit.Font = new System.Drawing.Font("맑은 고딕", 10F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(129)));
            this.lblTxIntervalUnit.Location = new System.Drawing.Point(318, 101);
            this.lblTxIntervalUnit.Name = "lblTxIntervalUnit";
            this.lblTxIntervalUnit.Size = new System.Drawing.Size(27, 19);
            this.lblTxIntervalUnit.TabIndex = 2;
            this.lblTxIntervalUnit.Text = "ms";
            // 
            // lblTxInterval
            // 
            this.lblTxInterval.AutoSize = true;
            this.lblTxInterval.Font = new System.Drawing.Font("맑은 고딕", 10F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(129)));
            this.lblTxInterval.Location = new System.Drawing.Point(12, 101);
            this.lblTxInterval.Name = "lblTxInterval";
            this.lblTxInterval.Size = new System.Drawing.Size(149, 19);
            this.lblTxInterval.TabIndex = 1;
            this.lblTxInterval.Text = "전송 주기 (TX Interval)";
            // 
            // txtTxPreview
            // 
            this.txtTxPreview.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.txtTxPreview.BackColor = System.Drawing.Color.White;
            this.txtTxPreview.Font = new System.Drawing.Font("Consolas", 10F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.txtTxPreview.Location = new System.Drawing.Point(12, 38);
            this.txtTxPreview.Name = "txtTxPreview";
            this.txtTxPreview.ReadOnly = true;
            this.txtTxPreview.Size = new System.Drawing.Size(996, 23);
            this.txtTxPreview.TabIndex = 0;
            // 
            // groupAdjustment
            // 
            this.groupAdjustment.Controls.Add(this.tableAdjustments);
            this.groupAdjustment.Dock = System.Windows.Forms.DockStyle.Fill;
            this.groupAdjustment.Font = new System.Drawing.Font("맑은 고딕", 10F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(129)));
            this.groupAdjustment.Location = new System.Drawing.Point(10, 78);
            this.groupAdjustment.Name = "groupAdjustment";
            this.groupAdjustment.Padding = new System.Windows.Forms.Padding(12, 28, 12, 12);
            this.groupAdjustment.Size = new System.Drawing.Size(1020, 337);
            this.groupAdjustment.TabIndex = 1;
            this.groupAdjustment.TabStop = false;
            this.groupAdjustment.Text = "4. 센서 값 조정 (Manual Adjustment)";
            // 
            // tableAdjustments
            // 
            this.tableAdjustments.ColumnCount = 4;
            this.tableAdjustments.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25F));
            this.tableAdjustments.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25F));
            this.tableAdjustments.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25F));
            this.tableAdjustments.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25F));
            this.tableAdjustments.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tableAdjustments.Location = new System.Drawing.Point(12, 46);
            this.tableAdjustments.Name = "tableAdjustments";
            this.tableAdjustments.RowCount = 1;
            this.tableAdjustments.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tableAdjustments.Size = new System.Drawing.Size(996, 279);
            this.tableAdjustments.TabIndex = 0;
            // 
            // panelHeader
            // 
            this.panelHeader.Controls.Add(this.lblConnection);
            this.panelHeader.Controls.Add(this.btnSerialSettings);
            this.panelHeader.Controls.Add(this.lblTitle);
            this.panelHeader.Controls.Add(this.lblStatus);
            this.panelHeader.Dock = System.Windows.Forms.DockStyle.Top;
            this.panelHeader.Location = new System.Drawing.Point(10, 10);
            this.panelHeader.Name = "panelHeader";
            this.panelHeader.Size = new System.Drawing.Size(1020, 68);
            this.panelHeader.TabIndex = 0;
            // 
            // lblConnection
            // 
            this.lblConnection.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.lblConnection.Location = new System.Drawing.Point(653, 6);
            this.lblConnection.Name = "lblConnection";
            this.lblConnection.Size = new System.Drawing.Size(220, 18);
            this.lblConnection.TabIndex = 2;
            this.lblConnection.Text = "COM1 / 9600 bps / Closed";
            this.lblConnection.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            // 
            // btnSerialSettings
            // 
            this.btnSerialSettings.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnSerialSettings.Location = new System.Drawing.Point(884, 3);
            this.btnSerialSettings.Name = "btnSerialSettings";
            this.btnSerialSettings.Size = new System.Drawing.Size(133, 28);
            this.btnSerialSettings.TabIndex = 1;
            this.btnSerialSettings.Text = "통신 설정...";
            this.btnSerialSettings.UseVisualStyleBackColor = true;
            this.btnSerialSettings.Click += new System.EventHandler(this.BtnSerialSettings_Click);
            // 
            // lblTitle
            // 
            this.lblTitle.AutoSize = true;
            this.lblTitle.Font = new System.Drawing.Font("맑은 고딕", 14F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(129)));
            this.lblTitle.Location = new System.Drawing.Point(2, 3);
            this.lblTitle.Name = "lblTitle";
            this.lblTitle.Size = new System.Drawing.Size(219, 25);
            this.lblTitle.TabIndex = 0;
            this.lblTitle.Text = "Level Sensor Simulator";
            // 
            // lblStatus
            // 
            this.lblStatus.AutoSize = true;
            this.lblStatus.Location = new System.Drawing.Point(5, 31);
            this.lblStatus.Name = "lblStatus";
            this.lblStatus.Size = new System.Drawing.Size(86, 15);
            this.lblStatus.TabIndex = 3;
            this.lblStatus.Text = "대기 중입니다.";
            // 
            // FormMain
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(1040, 573);
            this.Controls.Add(this.panelRoot);
            this.Font = new System.Drawing.Font("맑은 고딕", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(129)));
            this.MinimumSize = new System.Drawing.Size(980, 500);
            this.Name = "FormMain";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "Level Sensor Simulator";
            this.panelRoot.ResumeLayout(false);
            this.groupTxPreview.ResumeLayout(false);
            this.groupTxPreview.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.numTxInterval)).EndInit();
            this.groupAdjustment.ResumeLayout(false);
            this.panelHeader.ResumeLayout(false);
            this.panelHeader.PerformLayout();
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.Panel panelRoot;
        private System.Windows.Forms.GroupBox groupAdjustment;
        private System.Windows.Forms.TableLayoutPanel tableAdjustments;
        private System.Windows.Forms.Panel panelHeader;
        private System.Windows.Forms.Label lblConnection;
        private System.Windows.Forms.Button btnSerialSettings;
        private System.Windows.Forms.Label lblTitle;
        private System.Windows.Forms.Label lblStatus;
        private System.Windows.Forms.GroupBox groupTxPreview;
        private System.Windows.Forms.TextBox txtTxPreview;
        private System.Windows.Forms.NumericUpDown numTxInterval;
        private System.Windows.Forms.Label lblTxIntervalUnit;
        private System.Windows.Forms.Label lblTxInterval;
    }
}
