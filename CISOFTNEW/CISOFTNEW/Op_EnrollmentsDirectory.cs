using CISOFTDataOperations.Database;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using Microsoft.Data.SqlClient;
using System.Data;
using System.Drawing;
using System.Text;
using System.Windows.Forms;
using System.Text.RegularExpressions;

namespace CISOFTNEW
{
    public partial class Op_EnrollmentsDirectory : UserControl
    {
        public event EventHandler BackRequested;

        int SaldoFactura = 0;
        public Op_EnrollmentsDirectory()
        {
            InitializeComponent();

            cmbTipoAlumno.DropDownStyle = ComboBoxStyle.DropDownList;

            CargarTiposAlumnos();
            CargarGrupos();
            CargarEtapas();
            CargarNiveles();
            CargarSalones();
        }

        private bool _cargandoSalones;
        private void CargarSalones()
        {
            const string sql = @"
        SELECT
            ClassroomId,
            ClassroomDescription
        FROM dbo.Classrooms
        WHERE IsActive = 1
        ORDER BY ClassroomDescription;";

            try
            {
                DataSet ds = CISOFTDataOperations.Database.DataOperations.GetData(
                    CISOFTDataOperations.Database.Connection.NewCiSoft(),
                    sql);

                if (ds == null || ds.Tables.Count == 0)
                    return;

                DataTable Salones = ds.Tables[0].Copy();

                // Columna que se mostrará en el combo: PeriodDescription | PeriodCode.
                Salones.Columns.Add("SalonesDisplay", typeof(string));

                // Opción inicial.
                DataRow selecciona = Salones.NewRow();
                selecciona["ClassroomId"] = -1;
                selecciona["ClassroomDescription"] = "";
                selecciona["SalonesDisplay"] = "Seleccione un salón";
                Salones.Rows.InsertAt(selecciona, 0);

                _cargandoSalones = true;

                cmbSalon.DataSource = null;
                cmbSalon.DisplayMember = "SalonesDisplay";
                cmbSalon.ValueMember = "ClassroomId";
                cmbSalon.DataSource = Salones;
                cmbSalon.SelectedIndex = 0;
                cmbSalon.DropDownStyle = ComboBoxStyle.DropDownList;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "No se pudieron cargar los salones: " + ex.Message,
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _cargandoSalones = false;
            }
        }

        private void MostrarSalonAsignado(object classroomId)
        {
            DataTable salones = cmbSalon.DataSource as DataTable;

            if (salones == null || salones.Rows.Count == 0)
                return;

            _cargandoSalones = true;

            try
            {
                DataRow opcionInicial = salones.Rows[0];

                if (classroomId == null || classroomId == DBNull.Value)
                {
                    opcionInicial["SalonesDisplay"] = "No hay salón asignado";
                    cmbSalon.SelectedIndex = 0;
                }
                else
                {
                    opcionInicial["SalonesDisplay"] = "Seleccione un salón";
                    cmbSalon.SelectedValue = Convert.ToInt32(classroomId);
                }
            }
            finally
            {
                _cargandoSalones = false;
            }
        }

        private bool _cargandoNiveles;
        private void CargarNiveles()
        {
            const string sql = @"
        SELECT
            LevelId,
            LevelCode,
            LevelDescription
        FROM dbo.Levels
        WHERE IsActive = 1
        ORDER BY LevelDescription;";

            try
            {
                DataSet ds = CISOFTDataOperations.Database.DataOperations.GetData(
                    CISOFTDataOperations.Database.Connection.NewCiSoft(),
                    sql);

                if (ds == null || ds.Tables.Count == 0)
                    return;

                DataTable Niveles = ds.Tables[0].Copy();

                // Columna que se mostrará en el combo: PeriodDescription | PeriodCode.
                Niveles.Columns.Add("NivelesDisplay", typeof(string));

                foreach (DataRow fila in Niveles.Rows)
                {
                    fila["NivelesDisplay"] =
                        Convert.ToString(fila["LevelDescription"]) + " | " +
                        Convert.ToString(fila["LevelCode"]);
                }

                // Opción inicial.
                DataRow selecciona = Niveles.NewRow();
                selecciona["LevelId"] = DBNull.Value;
                selecciona["LevelDescription"] = "";
                selecciona["LevelCode"] = DBNull.Value;
                selecciona["NivelesDisplay"] = "Seleccione un nivel";
                Niveles.Rows.InsertAt(selecciona, 0);

                _cargandoNiveles = true;

                cmbNivel.DataSource = null;
                cmbNivel.DisplayMember = "NivelesDisplay";
                cmbNivel.ValueMember = "LevelId";
                cmbNivel.DataSource = Niveles;
                cmbNivel.SelectedIndex = 0;
                cmbNivel.DropDownStyle = ComboBoxStyle.DropDownList;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "No se pudieron cargar los niveles: " + ex.Message,
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _cargandoNiveles = false;
            }
        }

        private bool _cargandoEtapas;
        private void CargarEtapas()
        {
            const string sql = @"
        SELECT
            PeriodId,
            PeriodCode,
            PeriodDescription
        FROM dbo.AcademicPeriod
        WHERE IsActive = 1
        ORDER BY PeriodDescription;";

            try
            {
                DataSet ds = CISOFTDataOperations.Database.DataOperations.GetData(
                    CISOFTDataOperations.Database.Connection.NewCiSoft(),
                    sql);

                if (ds == null || ds.Tables.Count == 0)
                    return;

                DataTable Etapas = ds.Tables[0].Copy();

                // Columna que se mostrará en el combo: PeriodDescription | PeriodCode.
                Etapas.Columns.Add("EtapasDisplay", typeof(string));

                foreach (DataRow fila in Etapas.Rows)
                {
                    fila["EtapasDisplay"] =
                        Convert.ToString(fila["PeriodDescription"]) + " | " +
                        Convert.ToString(fila["PeriodCode"]);
                }

                // Opción inicial.
                DataRow selecciona = Etapas.NewRow();
                selecciona["PeriodId"] = DBNull.Value;
                selecciona["PeriodDescription"] = "";
                selecciona["PeriodCode"] = DBNull.Value;
                selecciona["EtapasDisplay"] = "Seleccione una etapa";
                Etapas.Rows.InsertAt(selecciona, 0);

                _cargandoEtapas = true;

                cmbEtapa.DataSource = null;
                cmbEtapa.DisplayMember = "EtapasDisplay";
                cmbEtapa.ValueMember = "PeriodId";
                cmbEtapa.DataSource = Etapas;
                cmbEtapa.SelectedIndex = 0;
                cmbEtapa.DropDownStyle = ComboBoxStyle.DropDownList;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "No se pudieron cargar las etapas: " + ex.Message,
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _cargandoEtapas = false;
            }
        }

        private bool _cargandoGrupos;

        private void CargarGrupos()
        {
            const string sql = @"
        SELECT
            GroupId,
            GroupCode,
            GroupName
        FROM dbo.Groups
        WHERE IsActive = 1
        ORDER BY GroupName;";

            try
            {
                DataSet ds = CISOFTDataOperations.Database.DataOperations.GetData(
                    CISOFTDataOperations.Database.Connection.NewCiSoft(),
                    sql);

                if (ds == null || ds.Tables.Count == 0)
                    return;

                DataTable grupos = ds.Tables[0].Copy();

                // Columna que se mostrará en el combo: GroupName | GroupCode.
                grupos.Columns.Add("GrupoDisplay", typeof(string));

                foreach (DataRow fila in grupos.Rows)
                {
                    fila["GrupoDisplay"] =
                        Convert.ToString(fila["GroupName"]) + " | " +
                        Convert.ToString(fila["GroupCode"]);
                }

                // Opción inicial.
                DataRow selecciona = grupos.NewRow();
                selecciona["GroupId"] = DBNull.Value;
                selecciona["GroupName"] = "";
                selecciona["GroupCode"] = DBNull.Value;
                selecciona["GrupoDisplay"] = "Seleccione un grupo";
                grupos.Rows.InsertAt(selecciona, 0);

                _cargandoGrupos = true;

                cmbCurso.DataSource = null;
                cmbCurso.DisplayMember = "GrupoDisplay";
                cmbCurso.ValueMember = "GroupId";
                cmbCurso.DataSource = grupos;
                cmbCurso.SelectedIndex = 0;
                cmbCurso.DropDownStyle = ComboBoxStyle.DropDownList;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "No se pudieron cargar los grupos: " + ex.Message,
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _cargandoGrupos = false;
            }
        }

        private bool _cargandoTiposAlumno;

        private void CargarTiposAlumnos()
        {
            const string sql = @"
                SELECT
                   StudentTypeId,
                   Description
                FROM dbo.StudentTypes
                WHERE IsActive = 1
                ORDER BY Description;";

            try
            {
                DataSet ds = CISOFTDataOperations.Database.DataOperations.GetData(
                    CISOFTDataOperations.Database.Connection.NewCiSoft(),
                    sql);

                if (ds == null || ds.Tables.Count == 0)
                    return;

                DataTable tipos = ds.Tables[0].Copy();

                // Primera opción del combo.
                DataRow selecciona = tipos.NewRow();
                selecciona["StudentTypeId"] = DBNull.Value;
                selecciona["Description"] = "Seleccione un tipo de alumno";
                tipos.Rows.InsertAt(selecciona, 0);

                _cargandoTiposAlumno = true;

                cmbTipoAlumno.DataSource = null;
                cmbTipoAlumno.DisplayMember = "Description";
                cmbTipoAlumno.ValueMember = "StudentTypeId";
                cmbTipoAlumno.DataSource = tipos;
                cmbTipoAlumno.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "No se pudieron cargar los tipos de alumno: " + ex.Message,
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _cargandoTiposAlumno = false;
            }
        }

        private void btnSalir_Click(object sender, EventArgs e)
        {
            BackRequested?.Invoke(this, EventArgs.Empty);
        }

        private void SeleccionarComboSeguro(ComboBox combo, DataRow datos, string nombreColumna)
        {
            if (datos.IsNull(nombreColumna))
            {
                combo.SelectedIndex = 0;
                return;
            }

            combo.SelectedValue = datos[nombreColumna];

            // Si el ID no está en las opciones cargadas, vuelve al elemento inicial.
            if (combo.SelectedIndex < 0)
                combo.SelectedIndex = 0;
        }

        private void btnBuscarAlumno_Click(object sender, EventArgs e)
        {
            string input = txtNombreAlumno.Text.Trim();

            if (string.IsNullOrWhiteSpace(input))
            {
                MessageBox.Show(
                    "Ingrese el ID o el nombre del alumno.",
                    "Dato requerido",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                txtNombreAlumno.Focus();
                return;
            }

            SqlParameter[] parametros;

            if (int.TryParse(input, out int studentId))
            {
                if (studentId <= 0)
                {
                    MessageBox.Show("El ID debe ser mayor que cero.");
                    txtNombreAlumno.Focus();
                    return;
                }

                parametros = new[]
                {
                    new SqlParameter("@StudentId", SqlDbType.Int)
                    {
                         Value = studentId
                     }
                 };
            }
            else if (Regex.IsMatch(input, @"^[a-zA-ZáéíóúÁÉÍÓÚñÑüÜ\s]+$"))
            {
                parametros = new[]
                {
                     new SqlParameter("@StudentName", SqlDbType.VarChar, 100)
                    {
                         Value = input
                    }
                  };
            }
            else
            {
                MessageBox.Show(
                    "Ingrese un ID numérico o un nombre válido.",
                    "Dato no válido",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                txtNombreAlumno.Focus();
                return;
            }

            try
            {
                DataSet dsAlumno =
                    CISOFTDataOperations.Database.DataOperations.ExecuteProcedure(
                        CISOFTDataOperations.Database.Connection.NewCiSoft(),
                        "dbo.NewCiSoft_GetInscriptionByStudent",
                        parametros);

                if (dsAlumno == null ||
                    dsAlumno.Tables.Count == 0 ||
                    dsAlumno.Tables[0].Rows.Count == 0)
                {
                    MessageBox.Show(
                        "No se encontró una inscripción para ese alumno.",
                        "Sin resultados",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);

                    return;
                }

                DataRow datosAlumno = dsAlumno.Tables[0].Rows[0];

                object classroomId = datosAlumno["ClassroomId"];

                if (datosAlumno.IsNull("ClassroomId"))
                {
                    MostrarSalonAsignado(DBNull.Value);
                }
                else
                {
                    MostrarSalonAsignado(classroomId);
                }

                // Aquí carga los datos en los controles de la pantalla.
                // lblNombreAlumno.Text = Convert.ToString(datosAlumno["StudentName"]);
                lblNoInscripcion.Text = Convert.ToString(datosAlumno["InscriptionId"]);
                lblEstadoInscripcion.Text = Convert.ToString(datosAlumno["Status"]);
                switch (lblEstadoInscripcion.Text)
                {
                    case "0":
                        lblEstadoInscripcion.ForeColor = Color.Black;
                        lblEstadoInscripcion.BackColor = Color.WhiteSmoke;
                        lblEstadoInscripcion.Text = "• Inactivo";
                        break;

                    case "1":
                        lblEstadoInscripcion.ForeColor = Color.Gold;
                        lblEstadoInscripcion.BackColor = Color.LightYellow;
                        lblEstadoInscripcion.Text = "• Activo";
                        break;

                    case "2":
                        lblEstadoInscripcion.ForeColor = Color.LimeGreen;
                        lblEstadoInscripcion.BackColor = Color.Honeydew;
                        lblEstadoInscripcion.Text = "• Pagado";
                        break;

                    case "3":
                        lblEstadoInscripcion.ForeColor = Color.Red;
                        lblEstadoInscripcion.BackColor = Color.MistyRose;
                        lblEstadoInscripcion.Text = "• Cancelado";
                        break;

                    default:
                        lblEstadoInscripcion.ForeColor = Color.White;
                        lblEstadoInscripcion.BackColor = Color.Black;
                        lblEstadoInscripcion.Text = "• Desconocido";
                        break;
                }
                lblEstadoCaptura.Text = Convert.ToString(datosAlumno["StatusCapture"]);
                switch (lblEstadoCaptura.Text)
                {
                    case "0":
                        lblEstadoCaptura.Text = "Borrador sin guardar";
                        break;

                    case "1":
                        lblEstadoCaptura.Text = "Guardado sin registrar";
                        break;

                    case "2":
                        lblEstadoCaptura.Text = "Registrado";
                        break;

                    default:
                        lblEstadoCaptura.Text = "Error de estado";
                        break;
                }
                dtActualizacion.Value = Convert.ToDateTime(datosAlumno["LastUpdate"]);
                txtNoInscripcion.Text = Convert.ToString(datosAlumno["InscriptionId"]);
                cmbTipoAlumno.SelectedValue = Convert.ToInt32(datosAlumno["StudentTypeId"]);
                txtNombreAlumno.Text = Convert.ToString(datosAlumno["StudentName"]);
                cmbCurso.SelectedValue = Convert.ToInt32(datosAlumno["GroupId"]);
                txtTeacherName.Text = Convert.ToString(datosAlumno["TeacherName"]);
                SeleccionarComboSeguro(cmbEtapa, datosAlumno, "PeriodId");
                SeleccionarComboSeguro(cmbNivel, datosAlumno, "LevelId");
                // Maneja DBNull dentro de este método; no conviertas ClassroomId aquí.
                MostrarSalonAsignado(datosAlumno["ClassroomId"]);
                if (!datosAlumno.IsNull("StartDate"))
                    dtpInicioCurso.Value = Convert.ToDateTime(datosAlumno["StartDate"]);

                if (!datosAlumno.IsNull("InscriptionDate"))
                    dtpFecInscripcion.Value =
                        Convert.ToDateTime(datosAlumno["InscriptionDate"]);
                txtHorarioCurso.Text = datosAlumno.IsNull("StarTime") ? "" : Convert.ToDateTime(datosAlumno["StarTime"]).ToString("hh:mm tt");
                txtCostoCurso.Text = datosAlumno.IsNull("Total") ? "" : Convert.ToDecimal(datosAlumno["Total"]).ToString("C2");
                txtBalanceCurso.Text = datosAlumno.IsNull("Balance") ? "" : Convert.ToDecimal(datosAlumno["Balance"]).ToString("C2");

            }

            catch (Exception ex)
            {
                MessageBox.Show(
                    "No se pudo buscar al alumno: " + ex.Message,
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void cmbEtapa_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (cmbEtapa.SelectedItem is DataRowView fila && fila["PeriodId"] != DBNull.Value)
            {
                lblCicloEscolar.Text = Convert.ToString(fila["PeriodCode"]);
            }
            else
            {
                lblCicloEscolar.Text = "";
            }
        }

        private void BuscarDocumentoTotal()
        {
            string DocumentNumber = txtFacturaSTGPlus.Text.Trim();

            DataSet ds = DataOperations.ExecuteProcedure(Connection.NewCiSoft(), "dbo.NewCiSoft_TotalPaymentByDocumentNumber",
                         new SqlParameter("@DocumentNumber", SqlDbType.VarChar, 50)
                         {
                             Value = DocumentNumber
                         });

            if (ds.Tables.Count > 0 && ds.Tables[0].Rows.Count > 0)
            {
                object resultado = ds.Tables[0].Rows[0]["TotalFactura"];

                if (resultado != DBNull.Value)
                    txtPagoCurso.Text = Convert.ToDecimal(resultado).ToString("C2");
            }
        }

        private void txtFacturaSTGPlus_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar == (char)Keys.Enter)
            {
                e.Handled = true; // Evita que el sonido de "ding" se reproduzca al presionar Enter.
                BuscarDocumentoTotal();
            }
        }
    }
}
