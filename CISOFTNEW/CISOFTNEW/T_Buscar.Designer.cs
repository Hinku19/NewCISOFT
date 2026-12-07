namespace CISOFTNEW
{
    partial class T_Buscar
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
            dgvBuscador = new DataGridView();
            ((System.ComponentModel.ISupportInitialize)dgvBuscador).BeginInit();
            SuspendLayout();
            // 
            // dgvBuscador
            // 
            dgvBuscador.BackgroundColor = Color.White;
            dgvBuscador.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            dgvBuscador.Dock = DockStyle.Fill;
            dgvBuscador.Location = new Point(12, 12);
            dgvBuscador.Name = "dgvBuscador";
            dgvBuscador.Size = new Size(552, 265);
            dgvBuscador.TabIndex = 0;
            dgvBuscador.CellDoubleClick += dgvBuscador_CellDoubleClick;
            // 
            // T_Buscar
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            BackColor = Color.FromArgb(238, 244, 237);
            Controls.Add(dgvBuscador);
            Name = "T_Buscar";
            Padding = new Padding(12);
            Size = new Size(576, 289);
            ((System.ComponentModel.ISupportInitialize)dgvBuscador).EndInit();
            ResumeLayout(false);
        }

        #endregion

        private DataGridView dgvBuscador;
    }
}
