namespace CISOFTNEW
{
    partial class Inicio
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

        private void InitializeComponent()
        {
            tlpInicio = new TableLayoutPanel();
            SuspendLayout();
            //
            // tlpInicio
            // Contenedor principal: una fila por cada zona del inicio (se llenan en Inicio.cs)
            //
            tlpInicio.AutoSize = true;
            tlpInicio.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            tlpInicio.BackColor = Color.Transparent;
            tlpInicio.ColumnCount = 1;
            tlpInicio.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tlpInicio.Dock = DockStyle.Top;
            tlpInicio.Location = new Point(32, 24);
            tlpInicio.Name = "tlpInicio";
            tlpInicio.RowCount = 6;
            tlpInicio.RowStyles.Add(new RowStyle(SizeType.Absolute, 82F));   // Encabezado: fecha, saludo y botones
            tlpInicio.RowStyles.Add(new RowStyle(SizeType.Absolute, 54F));   // "Resumen" y botón "Ocultar datos"
            tlpInicio.RowStyles.Add(new RowStyle(SizeType.Absolute, 112F));  // Indicadores (0 cuando están ocultos; ver AltoIndicadores)
            tlpInicio.RowStyles.Add(new RowStyle(SizeType.Absolute, 44F));   // Título "Académico"
            tlpInicio.RowStyles.Add(new RowStyle(SizeType.Absolute, 104F));  // Tarjetas de Académico
            tlpInicio.RowStyles.Add(new RowStyle(SizeType.Absolute, 214F));  // Administración + Catálogos
            tlpInicio.Size = new Size(1000, 610);
            tlpInicio.TabIndex = 0;
            //
            // Inicio
            //
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            AutoScroll = true;
            BackColor = Color.FromArgb(242, 244, 245);
            Controls.Add(tlpInicio);
            Name = "Inicio";
            Padding = new Padding(32, 24, 32, 24);
            Size = new Size(1064, 640);
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private TableLayoutPanel tlpInicio;
    }
}
