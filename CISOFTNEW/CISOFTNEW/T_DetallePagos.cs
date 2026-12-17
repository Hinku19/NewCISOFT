using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

namespace CISOFTNEW
{
    public partial class T_DetallePagos : UserControl
    {
        public T_DetallePagos()
        {
            InitializeComponent();
            ConfigurarGrid();
        }
        private void ConfigurarGrid()
        {
            dgvDetallePagos.AutoGenerateColumns = false;
            dgvDetallePagos.AllowUserToAddRows = false;
            dgvDetallePagos.ReadOnly = false; // Permite usar el checkbox.
            dgvDetallePagos.MultiSelect = false;
            dgvDetallePagos.SelectionMode =
                DataGridViewSelectionMode.FullRowSelect;
            dgvDetallePagos.RowHeadersVisible = false;
            dgvDetallePagos.AutoSizeColumnsMode =
                DataGridViewAutoSizeColumnsMode.Fill;

            dgvDetallePagos.Columns.Clear();

            // Checkbox para seleccionar el pago que se cancelará.
            dgvDetallePagos.Columns.Add(new DataGridViewCheckBoxColumn
            {
                Name = "colSeleccionar",
                HeaderText = "",
                Width = 35,
                ReadOnly = false,
                AutoSizeMode = DataGridViewAutoSizeColumnMode.None
            });

            AgregarColumna("colFecha", "Fecha", "Fecha", "dd/MM/yyyy");
            AgregarColumna("colFactura", "Factura de pago", "FacturaPago");
            AgregarColumna("colSaldoOriginal", "Saldo original", "SaldoOriginal", "C2");
            AgregarColumna("colImportePagado", "Importe pagado", "ImportePagado", "C2");
            AgregarColumna("colUsuario", "Usuario que aplicó", "Usuario");
            AgregarColumna("colEstado", "Estado", "Estado");

            // Se conserva para identificar el movimiento, pero no se muestra.
            dgvDetallePagos.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "colPayDetailsId",
                DataPropertyName = "PayDetailsId",
                Visible = false,
                ReadOnly = true
            });
        }

        private void AgregarColumna(
            string nombre,
            string encabezado,
            string campo,
            string formato = null)
        {
            var columna = new DataGridViewTextBoxColumn
            {
                Name = nombre,
                HeaderText = encabezado,
                DataPropertyName = campo,
                ReadOnly = true
            };

            if (!string.IsNullOrWhiteSpace(formato))
                columna.DefaultCellStyle.Format = formato;

            dgvDetallePagos.Columns.Add(columna);
        }

        public void CargarDetalle(DataTable datos)
        {
            dgvDetallePagos.DataSource = datos;
        }
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Func<List<int>, bool> CancelarPagos { get; set; }
        private void btnCancelarPago_Click(object sender, EventArgs e)
        {
            dgvDetallePagos.EndEdit();

            var ids = new List<int>();

            foreach (DataGridViewRow fila in dgvDetallePagos.Rows)
            {
                bool marcada =
                    fila.Cells["colSeleccionar"].Value != null &&
                    Convert.ToBoolean(fila.Cells["colSeleccionar"].Value);

                string estado = Convert.ToString(fila.Cells["colEstado"].Value);

                if (marcada && estado == "Aplicado")
                {
                    ids.Add(Convert.ToInt32(
                        fila.Cells["colPayDetailsId"].Value));
                }
            }

            if (ids.Count == 0)
            {
                MessageBox.Show("Marca uno o más pagos aplicados para cancelar.");
                return;
            }

            DialogResult confirmar = MessageBox.Show(
                "¿Deseas cancelar los pagos seleccionados?",
                "Confirmar cancelación",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (confirmar != DialogResult.Yes)
                return;

            if (CancelarPagos == null || !CancelarPagos(ids))
                return;

            MessageBox.Show(
                "Los pagos seleccionados se cancelaron correctamente.",
                "Pagos",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);

            Form ventana = FindForm();

            if (ventana != null)
            {
                ventana.DialogResult = DialogResult.OK;
                ventana.Close();
            }
        }
    }
}
