namespace CISOFTNEW
{
    partial class T_DetallePagos
    {
        /// <summary> 
        /// Variable del diseñador necesaria.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary> 
        /// Limpiar los recursos que se estén usando.
        /// </summary>
        /// <param name="disposing">true si los recursos administrados se deben desechar; false en caso contrario.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Código generado por el Diseñador de componentes

        /// <summary> 
        /// Método necesario para admitir el Diseñador. No se puede modificar
        /// el contenido de este método con el editor de código.
        /// </summary>
        private void InitializeComponent()
        {
            Guna.UI2.WinForms.Suite.CustomizableEdges customizableEdges1 = new Guna.UI2.WinForms.Suite.CustomizableEdges();
            Guna.UI2.WinForms.Suite.CustomizableEdges customizableEdges2 = new Guna.UI2.WinForms.Suite.CustomizableEdges();
            Guna.UI2.WinForms.Suite.CustomizableEdges customizableEdges3 = new Guna.UI2.WinForms.Suite.CustomizableEdges();
            Guna.UI2.WinForms.Suite.CustomizableEdges customizableEdges4 = new Guna.UI2.WinForms.Suite.CustomizableEdges();
            tlpMain = new TableLayoutPanel();
            pnlDataGrid = new Guna.UI2.WinForms.Guna2Panel();
            dgvDetallePagos = new DataGridView();
            tlpHeader = new TableLayoutPanel();
            flpHeaderAction = new FlowLayoutPanel();
            lblHistoryHelp = new Label();
            btnCancelarPago = new Guna.UI2.WinForms.Guna2Button();
            tlpMain.SuspendLayout();
            pnlDataGrid.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)dgvDetallePagos).BeginInit();
            tlpHeader.SuspendLayout();
            flpHeaderAction.SuspendLayout();
            SuspendLayout();
            // 
            // tlpMain
            // 
            tlpMain.ColumnCount = 1;
            tlpMain.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            tlpMain.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            tlpMain.Controls.Add(pnlDataGrid, 0, 1);
            tlpMain.Controls.Add(tlpHeader, 0, 0);
            tlpMain.Dock = DockStyle.Fill;
            tlpMain.Location = new Point(8, 8);
            tlpMain.Name = "tlpMain";
            tlpMain.RowCount = 2;
            tlpMain.RowStyles.Add(new RowStyle(SizeType.Percent, 12.9840546F));
            tlpMain.RowStyles.Add(new RowStyle(SizeType.Percent, 87.0159454F));
            tlpMain.Size = new Size(828, 439);
            tlpMain.TabIndex = 1;
            // 
            // pnlDataGrid
            // 
            pnlDataGrid.BackColor = Color.White;
            pnlDataGrid.BorderRadius = 10;
            pnlDataGrid.Controls.Add(dgvDetallePagos);
            pnlDataGrid.CustomizableEdges = customizableEdges1;
            pnlDataGrid.Dock = DockStyle.Fill;
            pnlDataGrid.Location = new Point(3, 60);
            pnlDataGrid.Name = "pnlDataGrid";
            pnlDataGrid.ShadowDecoration.CustomizableEdges = customizableEdges2;
            pnlDataGrid.Size = new Size(822, 376);
            pnlDataGrid.TabIndex = 0;
            // 
            // dgvDetallePagos
            // 
            dgvDetallePagos.BackgroundColor = Color.White;
            dgvDetallePagos.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            dgvDetallePagos.Dock = DockStyle.Fill;
            dgvDetallePagos.Location = new Point(0, 0);
            dgvDetallePagos.Name = "dgvDetallePagos";
            dgvDetallePagos.Size = new Size(822, 376);
            dgvDetallePagos.TabIndex = 2;
            // 
            // tlpHeader
            // 
            tlpHeader.ColumnCount = 2;
            tlpHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            tlpHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            tlpHeader.Controls.Add(lblHistoryHelp, 0, 0);
            tlpHeader.Controls.Add(flpHeaderAction, 1, 0);
            tlpHeader.Dock = DockStyle.Fill;
            tlpHeader.Location = new Point(3, 3);
            tlpHeader.Name = "tlpHeader";
            tlpHeader.RowCount = 1;
            tlpHeader.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            tlpHeader.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            tlpHeader.Size = new Size(822, 51);
            tlpHeader.TabIndex = 1;
            // 
            // flpHeaderAction
            // 
            flpHeaderAction.Controls.Add(btnCancelarPago);
            flpHeaderAction.Dock = DockStyle.Fill;
            flpHeaderAction.FlowDirection = FlowDirection.RightToLeft;
            flpHeaderAction.Location = new Point(414, 3);
            flpHeaderAction.Name = "flpHeaderAction";
            flpHeaderAction.Size = new Size(405, 45);
            flpHeaderAction.TabIndex = 2;
            // 
            // lblHistoryHelp
            // 
            lblHistoryHelp.AutoSize = true;
            lblHistoryHelp.BackColor = Color.Transparent;
            lblHistoryHelp.Dock = DockStyle.Fill;
            lblHistoryHelp.Font = new Font("Segoe UI Semibold", 11.25F, FontStyle.Bold, GraphicsUnit.Point, 0);
            lblHistoryHelp.ForeColor = Color.FromArgb(19, 64, 116);
            lblHistoryHelp.Location = new Point(3, 0);
            lblHistoryHelp.Name = "lblHistoryHelp";
            lblHistoryHelp.Size = new Size(405, 51);
            lblHistoryHelp.TabIndex = 3;
            lblHistoryHelp.Text = "La cancelación conserva el movimiento para auditoría";
            lblHistoryHelp.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // btnCancelarPago
            // 
            btnCancelarPago.BackColor = Color.Transparent;
            btnCancelarPago.BorderRadius = 10;
            btnCancelarPago.CustomizableEdges = customizableEdges3;
            btnCancelarPago.FillColor = Color.FromArgb(255, 240, 240);
            btnCancelarPago.Font = new Font("Segoe UI Semibold", 11.25F, FontStyle.Bold, GraphicsUnit.Point, 0);
            btnCancelarPago.ForeColor = Color.FromArgb(201, 53, 61);
            btnCancelarPago.Location = new Point(183, 3);
            btnCancelarPago.Name = "btnCancelarPago";
            btnCancelarPago.ShadowDecoration.CustomizableEdges = customizableEdges4;
            btnCancelarPago.Size = new Size(219, 42);
            btnCancelarPago.TabIndex = 3;
            btnCancelarPago.Text = "Cancelar pago seleccionado";
            btnCancelarPago.Click += btnCancelarPago_Click;
            // 
            // T_DetallePagos
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            BackColor = Color.FromArgb(238, 244, 237);
            Controls.Add(tlpMain);
            Name = "T_DetallePagos";
            Padding = new Padding(8);
            Size = new Size(844, 455);
            tlpMain.ResumeLayout(false);
            pnlDataGrid.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)dgvDetallePagos).EndInit();
            tlpHeader.ResumeLayout(false);
            tlpHeader.PerformLayout();
            flpHeaderAction.ResumeLayout(false);
            ResumeLayout(false);
        }

        #endregion

        private TableLayoutPanel tlpMain;
        private Guna.UI2.WinForms.Guna2Panel pnlDataGrid;
        private DataGridView dgvDetallePagos;
        private TableLayoutPanel tlpHeader;
        private FlowLayoutPanel flpHeaderAction;
        private Label lblHistoryHelp;
        private Guna.UI2.WinForms.Guna2Button btnCancelarPago;
    }
}
