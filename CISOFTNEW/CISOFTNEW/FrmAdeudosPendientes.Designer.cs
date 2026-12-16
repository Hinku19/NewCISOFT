namespace CISOFTNEW
{
    partial class FrmAdeudosPendientes
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            Guna.UI2.WinForms.Suite.CustomizableEdges customizableEdges1 = new Guna.UI2.WinForms.Suite.CustomizableEdges();
            Guna.UI2.WinForms.Suite.CustomizableEdges customizableEdges2 = new Guna.UI2.WinForms.Suite.CustomizableEdges();
            Guna.UI2.WinForms.Suite.CustomizableEdges customizableEdges3 = new Guna.UI2.WinForms.Suite.CustomizableEdges();
            Guna.UI2.WinForms.Suite.CustomizableEdges customizableEdges4 = new Guna.UI2.WinForms.Suite.CustomizableEdges();
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(FrmAdeudosPendientes));
            dgvAdeudos = new DataGridView();
            lblResumen = new Label();
            btnCerrar = new Guna.UI2.WinForms.Guna2Button();
            tlpMain = new TableLayoutPanel();
            guna2Panel1 = new Guna.UI2.WinForms.Guna2Panel();
            tlpMainHeader = new TableLayoutPanel();
            flowLayoutPanel1 = new FlowLayoutPanel();
            tlpHeaderLabels = new TableLayoutPanel();
            label1 = new Label();
            ((System.ComponentModel.ISupportInitialize)dgvAdeudos).BeginInit();
            tlpMain.SuspendLayout();
            guna2Panel1.SuspendLayout();
            tlpMainHeader.SuspendLayout();
            flowLayoutPanel1.SuspendLayout();
            tlpHeaderLabels.SuspendLayout();
            SuspendLayout();
            // 
            // dgvAdeudos
            // 
            dgvAdeudos.BackgroundColor = Color.White;
            dgvAdeudos.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            dgvAdeudos.Dock = DockStyle.Fill;
            dgvAdeudos.Location = new Point(0, 0);
            dgvAdeudos.Name = "dgvAdeudos";
            dgvAdeudos.Size = new Size(794, 349);
            dgvAdeudos.TabIndex = 0;
            // 
            // lblResumen
            // 
            lblResumen.AutoSize = true;
            lblResumen.Dock = DockStyle.Fill;
            lblResumen.Font = new Font("Segoe UI Semibold", 14.25F, FontStyle.Bold, GraphicsUnit.Point, 0);
            lblResumen.ForeColor = Color.FromArgb(104, 132, 160);
            lblResumen.Location = new Point(3, 41);
            lblResumen.Name = "lblResumen";
            lblResumen.Size = new Size(385, 42);
            lblResumen.TabIndex = 1;
            lblResumen.Text = "label1";
            lblResumen.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // btnCerrar
            // 
            btnCerrar.BorderRadius = 10;
            btnCerrar.CustomizableEdges = customizableEdges1;
            btnCerrar.DisabledState.BorderColor = Color.DarkGray;
            btnCerrar.DisabledState.CustomBorderColor = Color.DarkGray;
            btnCerrar.DisabledState.FillColor = Color.FromArgb(169, 169, 169);
            btnCerrar.DisabledState.ForeColor = Color.FromArgb(141, 141, 141);
            btnCerrar.FillColor = Color.FromArgb(255, 240, 240);
            btnCerrar.Font = new Font("Segoe UI Semibold", 12F, FontStyle.Bold, GraphicsUnit.Point, 0);
            btnCerrar.ForeColor = Color.FromArgb(201, 53, 61);
            btnCerrar.HoverState.FillColor = Color.RosyBrown;
            btnCerrar.Location = new Point(273, 3);
            btnCerrar.Name = "btnCerrar";
            btnCerrar.ShadowDecoration.CustomizableEdges = customizableEdges2;
            btnCerrar.Size = new Size(115, 38);
            btnCerrar.TabIndex = 2;
            btnCerrar.Text = "Cerrar";
            // 
            // tlpMain
            // 
            tlpMain.ColumnCount = 1;
            tlpMain.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            tlpMain.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            tlpMain.Controls.Add(guna2Panel1, 0, 1);
            tlpMain.Controls.Add(tlpMainHeader, 0, 0);
            tlpMain.Dock = DockStyle.Fill;
            tlpMain.Location = new Point(0, 0);
            tlpMain.Name = "tlpMain";
            tlpMain.RowCount = 2;
            tlpMain.RowStyles.Add(new RowStyle(SizeType.Percent, 21.11111F));
            tlpMain.RowStyles.Add(new RowStyle(SizeType.Percent, 78.8888855F));
            tlpMain.Size = new Size(800, 450);
            tlpMain.TabIndex = 3;
            // 
            // guna2Panel1
            // 
            guna2Panel1.BackColor = Color.White;
            guna2Panel1.BorderRadius = 10;
            guna2Panel1.Controls.Add(dgvAdeudos);
            guna2Panel1.CustomizableEdges = customizableEdges3;
            guna2Panel1.Dock = DockStyle.Fill;
            guna2Panel1.Location = new Point(3, 98);
            guna2Panel1.Name = "guna2Panel1";
            guna2Panel1.ShadowDecoration.CustomizableEdges = customizableEdges4;
            guna2Panel1.Size = new Size(794, 349);
            guna2Panel1.TabIndex = 0;
            // 
            // tlpMainHeader
            // 
            tlpMainHeader.ColumnCount = 2;
            tlpMainHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            tlpMainHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            tlpMainHeader.Controls.Add(flowLayoutPanel1, 1, 0);
            tlpMainHeader.Controls.Add(tlpHeaderLabels, 0, 0);
            tlpMainHeader.Dock = DockStyle.Fill;
            tlpMainHeader.Location = new Point(3, 3);
            tlpMainHeader.Name = "tlpMainHeader";
            tlpMainHeader.RowCount = 1;
            tlpMainHeader.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            tlpMainHeader.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            tlpMainHeader.Size = new Size(794, 89);
            tlpMainHeader.TabIndex = 1;
            // 
            // flowLayoutPanel1
            // 
            flowLayoutPanel1.Controls.Add(btnCerrar);
            flowLayoutPanel1.Dock = DockStyle.Fill;
            flowLayoutPanel1.FlowDirection = FlowDirection.RightToLeft;
            flowLayoutPanel1.Location = new Point(400, 3);
            flowLayoutPanel1.Name = "flowLayoutPanel1";
            flowLayoutPanel1.Size = new Size(391, 83);
            flowLayoutPanel1.TabIndex = 0;
            // 
            // tlpHeaderLabels
            // 
            tlpHeaderLabels.ColumnCount = 1;
            tlpHeaderLabels.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            tlpHeaderLabels.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            tlpHeaderLabels.Controls.Add(lblResumen, 0, 1);
            tlpHeaderLabels.Controls.Add(label1, 0, 0);
            tlpHeaderLabels.Dock = DockStyle.Fill;
            tlpHeaderLabels.Location = new Point(3, 3);
            tlpHeaderLabels.Name = "tlpHeaderLabels";
            tlpHeaderLabels.RowCount = 2;
            tlpHeaderLabels.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            tlpHeaderLabels.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            tlpHeaderLabels.Size = new Size(391, 83);
            tlpHeaderLabels.TabIndex = 1;
            // 
            // label1
            // 
            label1.AutoSize = true;
            label1.Dock = DockStyle.Fill;
            label1.Font = new Font("Segoe UI Semibold", 12F, FontStyle.Bold, GraphicsUnit.Point, 0);
            label1.ForeColor = Color.FromArgb(19, 64, 116);
            label1.Location = new Point(3, 0);
            label1.Name = "label1";
            label1.Size = new Size(385, 41);
            label1.TabIndex = 2;
            label1.Text = "Total de adeudo actual";
            label1.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // FrmAdeudosPendientes
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            BackColor = Color.FromArgb(238, 244, 237);
            ClientSize = new Size(800, 450);
            Controls.Add(tlpMain);
            Icon = (Icon)resources.GetObject("$this.Icon");
            Name = "FrmAdeudosPendientes";
            Text = "Adeudos pendientes";
            ((System.ComponentModel.ISupportInitialize)dgvAdeudos).EndInit();
            tlpMain.ResumeLayout(false);
            guna2Panel1.ResumeLayout(false);
            tlpMainHeader.ResumeLayout(false);
            flowLayoutPanel1.ResumeLayout(false);
            tlpHeaderLabels.ResumeLayout(false);
            tlpHeaderLabels.PerformLayout();
            ResumeLayout(false);
        }

        #endregion

        private DataGridView dgvAdeudos;
        private Label lblResumen;
        private Guna.UI2.WinForms.Guna2Button btnCerrar;
        private TableLayoutPanel tlpMain;
        private Guna.UI2.WinForms.Guna2Panel guna2Panel1;
        private TableLayoutPanel tlpMainHeader;
        private FlowLayoutPanel flowLayoutPanel1;
        private TableLayoutPanel tlpHeaderLabels;
        private Label label1;
    }
}