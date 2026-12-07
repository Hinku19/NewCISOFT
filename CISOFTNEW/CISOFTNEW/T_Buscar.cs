using Microsoft.Data.SqlClient;
using System;
using System.Data;
using System.Windows.Forms;
using DbDataOperations = CISOFTDataOperations.Database.DataOperations;

namespace CISOFTNEW
{
    public partial class T_Buscar : UserControl
    {
        public event EventHandler<AlumnoSeleccionadoEventArgs> AlumnoSeleccionado;
        public event EventHandler SolicitudCerrar;

        public T_Buscar()
        {
            InitializeComponent();

            dgvBuscador.AutoGenerateColumns = true;
            dgvBuscador.ReadOnly = true;
            dgvBuscador.MultiSelect = false;
            dgvBuscador.SelectionMode =
                DataGridViewSelectionMode.FullRowSelect;
            dgvBuscador.AllowUserToAddRows = false;
            dgvBuscador.RowHeadersVisible = false;

            dgvBuscador.CellDoubleClick -= dgvBuscador_CellDoubleClick;
            dgvBuscador.CellDoubleClick += dgvBuscador_CellDoubleClick;
        }

        public void BuscarPorNombre(string nombre)
        {
            nombre = (nombre ?? "").Trim();

            if (nombre.Length < 2)
            {
                dgvBuscador.DataSource = null;
                return;
            }

            try
            {
                DataSet ds = DbDataOperations.ExecuteProcedure(
                    CISOFTDataOperations.Database.Connection.NewCiSoft(),
                    "dbo.NewCiSoft_SearchStudent",
                    new SqlParameter("@StudentId", SqlDbType.Int)
                    {
                        Value = DBNull.Value
                    },
                    new SqlParameter("@StudentName", SqlDbType.VarChar, 100)
                    {
                        Value = nombre
                    });

                dgvBuscador.DataSource =
                    ds != null && ds.Tables.Count > 0
                        ? ds.Tables[0]
                        : null;

                if (dgvBuscador.Columns.Contains("StudentId"))
                {
                    dgvBuscador.Columns["StudentId"].HeaderText = "ID alumno";
                    dgvBuscador.Columns["StudentId"].Width = 90;
                }

                if (dgvBuscador.Columns.Contains("StudentName"))
                {
                    dgvBuscador.Columns["StudentName"].HeaderText =
                        "Nombre del alumno";

                    dgvBuscador.Columns["StudentName"].AutoSizeMode =
                        DataGridViewAutoSizeColumnMode.Fill;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "No se pudieron buscar los alumnos: " + ex.Message,
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void dgvBuscador_CellDoubleClick(
            object sender,
            DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0)
                return;

            DataRowView fila =
                dgvBuscador.Rows[e.RowIndex].DataBoundItem as DataRowView;

            if (fila == null ||
                fila["StudentId"] == DBNull.Value ||
                fila["StudentName"] == DBNull.Value)
            {
                return;
            }

            AlumnoSeleccionado?.Invoke(
                this,
                new AlumnoSeleccionadoEventArgs(
                    Convert.ToInt32(fila["StudentId"]),
                    Convert.ToString(fila["StudentName"])));
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape)
            {
                SolicitudCerrar?.Invoke(this, EventArgs.Empty);
                return true;
            }

            return base.ProcessCmdKey(ref msg, keyData);
        }
    }
}
