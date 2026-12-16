using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using CISOFTNEW.Servicios;

namespace CISOFTNEW
{
    public partial class FrmAdeudosPendientes : Form
    {
        public FrmAdeudosPendientes()
        {
            InitializeComponent();

            Load += FrmAdeudosPendientes_Load;
            btnCerrar.Click += (s, e) => Close();

            dgvAdeudos.ReadOnly = true;
            dgvAdeudos.AllowUserToAddRows = false;
            dgvAdeudos.MultiSelect = false;
            dgvAdeudos.SelectionMode =
                DataGridViewSelectionMode.FullRowSelect;
            dgvAdeudos.AutoSizeColumnsMode =
                DataGridViewAutoSizeColumnsMode.Fill;
            dgvAdeudos.RowHeadersVisible = false;

            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            Size = new Size(850, 500);
        }

        private void FrmAdeudosPendientes_Load(object sender, EventArgs e)
        {
            try
            {
                var servicio = new ServicioAdeudosPendientes();
                DataTable datos = servicio.ObtenerAlumnosConAdeudo();

                dgvAdeudos.DataSource = datos;

                dgvAdeudos.ColumnHeadersDefaultCellStyle.Alignment =
                    DataGridViewContentAlignment.MiddleCenter;

                dgvAdeudos.DefaultCellStyle.Alignment =
                    DataGridViewContentAlignment.MiddleCenter;

                if (dgvAdeudos.Columns.Contains("StudentId"))
                {
                    dgvAdeudos.Columns["StudentId"].HeaderText = "Matrícula";
                    dgvAdeudos.Columns["StudentId"].FillWeight = 15;
                }

                if (dgvAdeudos.Columns.Contains("StudentName"))
                {
                    dgvAdeudos.Columns["StudentName"].HeaderText = "Alumno";
                    dgvAdeudos.Columns["StudentName"].FillWeight = 45;
                }

                if (dgvAdeudos.Columns.Contains("TotalDebt"))
                {
                    dgvAdeudos.Columns["TotalDebt"].HeaderText = "Adeudo total";
                    dgvAdeudos.Columns["TotalDebt"].DefaultCellStyle.Format = "C2";
                    dgvAdeudos.Columns["TotalDebt"].FillWeight = 20;
                }

                if (dgvAdeudos.Columns.Contains("UnpaidInscriptionCount"))
                {
                    dgvAdeudos.Columns["UnpaidInscriptionCount"].HeaderText =
                        "Inscripciones pendientes";
                    dgvAdeudos.Columns["UnpaidInscriptionCount"].FillWeight = 20;
                }

                //if (dgvAdeudos.Columns.Contains("StudentId"))
                //    dgvAdeudos.Columns["StudentId"].HeaderText = "Matrícula";

                //if (dgvAdeudos.Columns.Contains("StudentName"))
                //    dgvAdeudos.Columns["StudentName"].HeaderText = "Alumno";

                //if (dgvAdeudos.Columns.Contains("TotalDebt"))
                //{
                //    dgvAdeudos.Columns["TotalDebt"].HeaderText = "Adeudo total";
                //    dgvAdeudos.Columns["TotalDebt"].DefaultCellStyle.Format = "C2";
                //}

                //if (dgvAdeudos.Columns.Contains("UnpaidInscriptionCount"))
                //    dgvAdeudos.Columns["UnpaidInscriptionCount"].HeaderText =
                //        "Inscripciones pendientes";

                decimal totalAdeudo = 0;

                foreach (DataRow fila in datos.Rows)
                {
                    if (fila["TotalDebt"] != DBNull.Value)
                        totalAdeudo += Convert.ToDecimal(fila["TotalDebt"]);
                }

                lblResumen.Text =
                    datos.Rows.Count + " alumnos con adeudo | Total: " +
                    totalAdeudo.ToString("C2");
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "No se pudieron cargar los adeudos: " + ex.Message,
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }
    }
}
