using Microsoft.Data.SqlClient;
using System;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using DbDataOperations = CISOFTDataOperations.Database.DataOperations;
using UserSession = CISOFTDataOperations.Security.UserSession;

namespace CISOFTNEW
{
    // Datos que T_Buscar devuelve cuando se elige un alumno.
    public class AlumnoSeleccionadoEventArgs : EventArgs
    {
        public int StudentId { get; private set; }
        public string StudentName { get; private set; }

        public AlumnoSeleccionadoEventArgs(int studentId, string studentName)
        {
            StudentId = studentId;
            StudentName = studentName;
        }
    }

    public partial class Op_EnrollmentsDirectory : UserControl
    {
        private UserSession _session;
        private int? _studentIdSeleccionado;

        private readonly System.Windows.Forms.Timer _timerBuscador =
            new System.Windows.Forms.Timer();

        private Form _ventanaBuscador;
        private T_Buscar _controlBuscador;

        private bool _seleccionandoAlumno;
        private bool _inicializado;
        private bool _cargandoSalones;
        private bool _cargandoNiveles;
        private bool _cargandoEtapas;
        private bool _cargandoGrupos;
        private bool _cargandoTiposAlumno;

        private decimal _saldoDisponibleFactura;
        private decimal _totalInscripcion;
        private decimal _importeAplicarVistaPrevia;

        public event EventHandler BackRequested;

        // El diseñador necesita el constructor sin parámetros.
        public Op_EnrollmentsDirectory() : this(null)
        {
        }

        public Op_EnrollmentsDirectory(UserSession sesion)
        {
            InitializeComponent();
            _session = sesion;

            // Load se ejecuta al abrir el control, no al dibujarlo en el diseñador.
            Load += Op_EnrollmentsDirectory_Load;
        }

        private void Op_EnrollmentsDirectory_Load(object sender, EventArgs e)
        {
            if (_inicializado ||
                LicenseManager.UsageMode == LicenseUsageMode.Designtime)
            {
                return;
            }

            _inicializado = true;

            // Evita que un evento quede conectado dos veces.
            txtNombreAlumno.TextChanged -= txtNombreAlumno_TextChanged;
            txtNombreAlumno.TextChanged += txtNombreAlumno_TextChanged;

            //txtAlumnoId.TextChanged -= txtAlumnoId_TextChanged;
            //txtAlumnoId.TextChanged += txtAlumnoId_TextChanged;

            //txtAlumnoId.KeyPress -= txtAlumnoId_KeyPress;
            //txtAlumnoId.KeyPress += txtAlumnoId_KeyPress;

            txtFacturaSTGPlus.KeyPress -= txtFacturaSTGPlus_KeyPress;
            txtFacturaSTGPlus.KeyPress += txtFacturaSTGPlus_KeyPress;

            cmbTipoAlumno.SelectedIndexChanged -= cmbTipoAlumno_SelectedIndexChanged;
            cmbTipoAlumno.SelectedIndexChanged += cmbTipoAlumno_SelectedIndexChanged;

            cmbCurso.SelectedIndexChanged -= cmbCurso_SelectedIndexChanged;
            cmbCurso.SelectedIndexChanged += cmbCurso_SelectedIndexChanged;

            cmbEtapa.SelectedIndexChanged -= cmbEtapa_SelectedIndexChanged;
            cmbEtapa.SelectedIndexChanged += cmbEtapa_SelectedIndexChanged;

            btnBuscarAlumno.Click -= btnBuscarAlumno_Click;
            btnBuscarAlumno.Click += btnBuscarAlumno_Click;

            btnGuardar.Click -= btnGuardar_Click;
            btnGuardar.Click += btnGuardar_Click;

            btnSalir.Click -= btnSalir_Click;
            btnSalir.Click += btnSalir_Click;

            _timerBuscador.Interval = 350;
            _timerBuscador.Tick -= TimerBuscador_Tick;
            _timerBuscador.Tick += TimerBuscador_Tick;

            cmbTipoAlumno.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbCurso.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbEtapa.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbNivel.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbSalon.DropDownStyle = ComboBoxStyle.DropDownList;

            dtpFecInscripcion.Value = DateTime.Today;

            CargarTiposAlumnos();
            CargarGrupos();
            CargarEtapas();
            CargarNiveles();
            CargarSalones();
        }

        #region Cargar combos

        private void CargarTiposAlumnos()
        {
            const string sql = @"
                SELECT StudentTypeId, Description, Pricing
                FROM dbo.StudentTypes
                WHERE IsActive = 1
                ORDER BY Description;";

            try
            {
                DataSet ds = DbDataOperations.GetData(
                    CISOFTDataOperations.Database.Connection.NewCiSoft(),
                    sql);

                if (ds == null || ds.Tables.Count == 0)
                    return;

                DataTable tipos = ds.Tables[0].Copy();

                DataRow opcion = tipos.NewRow();
                opcion["StudentTypeId"] = -1;
                opcion["Description"] = "Seleccione un tipo de alumno";
                opcion["Pricing"] = 0;
                tipos.Rows.InsertAt(opcion, 0);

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

        private void CargarGrupos()
        {
            const string sql = @"
                SELECT GroupId, GroupCode, GroupName
                FROM dbo.[Groups]
                WHERE IsActive = 1
                ORDER BY GroupName;";

            try
            {
                DataSet ds = DbDataOperations.GetData(
                    CISOFTDataOperations.Database.Connection.NewCiSoft(),
                    sql);

                if (ds == null || ds.Tables.Count == 0)
                    return;

                DataTable grupos = ds.Tables[0].Copy();
                grupos.Columns.Add("GrupoDisplay", typeof(string));

                foreach (DataRow fila in grupos.Rows)
                {
                    fila["GrupoDisplay"] =
                        Convert.ToString(fila["GroupName"]) + " | " +
                        Convert.ToString(fila["GroupCode"]);
                }

                DataRow opcion = grupos.NewRow();
                opcion["GroupId"] = -1;
                opcion["GroupName"] = "";
                opcion["GroupCode"] = 0;
                opcion["GrupoDisplay"] = "Seleccione un grupo";
                grupos.Rows.InsertAt(opcion, 0);

                _cargandoGrupos = true;

                cmbCurso.DataSource = null;
                cmbCurso.DisplayMember = "GrupoDisplay";
                cmbCurso.ValueMember = "GroupId";
                cmbCurso.DataSource = grupos;
                cmbCurso.SelectedIndex = 0;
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

        private void CargarEtapas()
        {
            const string sql = @"
                SELECT PeriodId, PeriodCode, PeriodDescription
                FROM dbo.AcademicPeriod
                WHERE IsActive = 1
                ORDER BY PeriodDescription;";

            try
            {
                DataSet ds = DbDataOperations.GetData(
                    CISOFTDataOperations.Database.Connection.NewCiSoft(),
                    sql);

                if (ds == null || ds.Tables.Count == 0)
                    return;

                DataTable etapas = ds.Tables[0].Copy();
                etapas.Columns.Add("EtapasDisplay", typeof(string));

                foreach (DataRow fila in etapas.Rows)
                {
                    fila["EtapasDisplay"] =
                        Convert.ToString(fila["PeriodDescription"]) + " | " +
                        Convert.ToString(fila["PeriodCode"]);
                }

                DataRow opcion = etapas.NewRow();
                opcion["PeriodId"] = -1;
                opcion["PeriodCode"] = 0;
                opcion["PeriodDescription"] = "";
                opcion["EtapasDisplay"] = "Seleccione una etapa";
                etapas.Rows.InsertAt(opcion, 0);

                _cargandoEtapas = true;

                cmbEtapa.DataSource = null;
                cmbEtapa.DisplayMember = "EtapasDisplay";
                cmbEtapa.ValueMember = "PeriodId";
                cmbEtapa.DataSource = etapas;
                cmbEtapa.SelectedIndex = 0;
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

        private void CargarNiveles()
        {
            const string sql = @"
                SELECT LevelId, LevelCode, LevelDescription
                FROM dbo.Levels
                WHERE IsActive = 1
                ORDER BY LevelDescription;";

            try
            {
                DataSet ds = DbDataOperations.GetData(
                    CISOFTDataOperations.Database.Connection.NewCiSoft(),
                    sql);

                if (ds == null || ds.Tables.Count == 0)
                    return;

                DataTable niveles = ds.Tables[0].Copy();
                niveles.Columns.Add("NivelesDisplay", typeof(string));

                foreach (DataRow fila in niveles.Rows)
                {
                    fila["NivelesDisplay"] =
                        Convert.ToString(fila["LevelDescription"]) + " | " +
                        Convert.ToString(fila["LevelCode"]);
                }

                DataRow opcion = niveles.NewRow();
                opcion["LevelId"] = -1;
                opcion["LevelCode"] = "";
                opcion["LevelDescription"] = "";
                opcion["NivelesDisplay"] = "Seleccione un nivel";
                niveles.Rows.InsertAt(opcion, 0);

                _cargandoNiveles = true;

                cmbNivel.DataSource = null;
                cmbNivel.DisplayMember = "NivelesDisplay";
                cmbNivel.ValueMember = "LevelId";
                cmbNivel.DataSource = niveles;
                cmbNivel.SelectedIndex = 0;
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

        private void CargarSalones()
        {
            const string sql = @"
                SELECT ClassroomId, ClassroomDescription
                FROM dbo.Classrooms
                WHERE IsActive = 1
                ORDER BY ClassroomDescription;";

            try
            {
                DataSet ds = DbDataOperations.GetData(
                    CISOFTDataOperations.Database.Connection.NewCiSoft(),
                    sql);

                if (ds == null || ds.Tables.Count == 0)
                    return;

                DataTable salones = ds.Tables[0].Copy();
                salones.Columns.Add("SalonesDisplay", typeof(string));

                foreach (DataRow fila in salones.Rows)
                    fila["SalonesDisplay"] = Convert.ToString(fila["ClassroomDescription"]);

                DataRow opcion = salones.NewRow();
                opcion["ClassroomId"] = -1;
                opcion["ClassroomDescription"] = "";
                opcion["SalonesDisplay"] = "Seleccione un salón";
                salones.Rows.InsertAt(opcion, 0);

                _cargandoSalones = true;

                cmbSalon.DataSource = null;
                cmbSalon.DisplayMember = "SalonesDisplay";
                cmbSalon.ValueMember = "ClassroomId";
                cmbSalon.DataSource = salones;
                cmbSalon.SelectedIndex = 0;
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

        #endregion

        #region Selecciones de tipo y grupo

        private void cmbTipoAlumno_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_cargandoTiposAlumno)
                return;

            if (cmbTipoAlumno.SelectedItem is DataRowView fila &&
                Convert.ToInt32(fila["StudentTypeId"]) > 0)
            {
                _totalInscripcion = Convert.ToDecimal(fila["Pricing"]);
                txtCostoCurso.Text = _totalInscripcion.ToString("C2");
            }
            else
            {
                _totalInscripcion = 0;
                txtCostoCurso.Clear();
            }

            ActualizarVistaPreviaPago();
        }

        private void cmbCurso_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_cargandoGrupos ||
                cmbCurso.SelectedValue == null ||
                cmbCurso.SelectedValue == DBNull.Value)
            {
                return;
            }

            if (!int.TryParse(Convert.ToString(cmbCurso.SelectedValue), out int groupId) ||
                groupId <= 0)
            {
                return;
            }

            CargarDatosDelGrupo(groupId);
        }

        private void CargarDatosDelGrupo(int groupId)
        {
            // groupId ya se convirtió a entero, no se toma texto libre del usuario.
            string sql = @"
                SELECT
                    G.PeriodId,
                    G.LevelId,
                    G.ClassroomId,
                    AP.StartDate,
                    G.StarTime,
                    LTRIM(RTRIM(
                        ISNULL(T.FirstName, '') + ' ' +
                        ISNULL(T.PaternalSurname, '') + ' ' +
                        ISNULL(T.MaternalSurname, '')
                    )) AS TeacherName
                FROM dbo.[Groups] AS G
                INNER JOIN dbo.AcademicPeriod AS AP
                    ON AP.PeriodId = G.PeriodId
                INNER JOIN dbo.Levels AS L
                    ON L.LevelId = G.LevelId
                LEFT JOIN dbo.Classrooms AS C
                    ON C.ClassroomId = G.ClassroomId
                LEFT JOIN dbo.Teachers AS T
                    ON T.TeacherId = G.TeacherId
                WHERE G.GroupId = " + groupId + ";";

            try
            {
                DataSet ds = DbDataOperations.GetData(
                    CISOFTDataOperations.Database.Connection.NewCiSoft(),
                    sql);

                if (ds == null || ds.Tables.Count == 0 ||
                    ds.Tables[0].Rows.Count == 0)
                {
                    return;
                }

                DataRow fila = ds.Tables[0].Rows[0];

                SeleccionarComboSeguro(cmbEtapa, fila, "PeriodId");
                SeleccionarComboSeguro(cmbNivel, fila, "LevelId");
                MostrarSalonAsignado(fila["ClassroomId"]);

                if (!fila.IsNull("StartDate"))
                    dtpInicioCurso.Value = Convert.ToDateTime(fila["StartDate"]);

                txtHorarioCurso.Text = fila.IsNull("StarTime")
                    ? ""
                    : Convert.ToDateTime(fila["StarTime"]).ToString("hh:mm tt");

                txtTeacherName.Text = Convert.ToString(fila["TeacherName"]);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "No se pudieron cargar los datos del grupo: " + ex.Message,
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void cmbEtapa_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (cmbEtapa.SelectedItem is DataRowView fila &&
                fila["PeriodId"] != DBNull.Value &&
                Convert.ToInt32(fila["PeriodId"]) > 0)
            {
                lblCicloEscolar.Text = Convert.ToString(fila["PeriodCode"]);
            }
            else
            {
                lblCicloEscolar.Text = "";
            }
        }

        private void SeleccionarComboSeguro(
            ComboBox combo,
            DataRow datos,
            string nombreColumna)
        {
            if (datos.IsNull(nombreColumna))
            {
                combo.SelectedIndex = 0;
                return;
            }

            combo.SelectedValue = datos[nombreColumna];

            if (combo.SelectedIndex < 0)
                combo.SelectedIndex = 0;
        }

        private void MostrarSalonAsignado(object classroomId)
        {
            DataTable salones = cmbSalon.DataSource as DataTable;

            if (salones == null || salones.Rows.Count == 0)
                return;

            _cargandoSalones = true;

            try
            {
                if (classroomId == null || classroomId == DBNull.Value)
                {
                    salones.Rows[0]["SalonesDisplay"] = "No hay salón asignado";
                    cmbSalon.SelectedIndex = 0;
                }
                else
                {
                    salones.Rows[0]["SalonesDisplay"] = "Seleccione un salón";
                    cmbSalon.SelectedValue = Convert.ToInt32(classroomId);
                }
            }
            finally
            {
                _cargandoSalones = false;
            }
        }

        #endregion

        #region Búsqueda y selección del alumno

        private void txtNombreAlumno_TextChanged(object sender, EventArgs e)
        {
            if (_seleccionandoAlumno)
                return;

            _studentIdSeleccionado = null;
            _timerBuscador.Stop();

            string texto = txtNombreAlumno.Text.Trim();

            if (int.TryParse(texto, out _))
            {
                CerrarVentanaBuscador();
                return;
            }

            if (texto.Length < 2)
            {
                CerrarVentanaBuscador();
                return;
            }

            _timerBuscador.Start();
        }

        private void txtAlumnoId_TextChanged(object sender, EventArgs e)
        {
            if (!_seleccionandoAlumno)
                _studentIdSeleccionado = null;
        }

        private void TimerBuscador_Tick(object sender, EventArgs e)
        {
            _timerBuscador.Stop();

            string nombre = txtNombreAlumno.Text.Trim();

            if (nombre.Length >= 2)
                MostrarVentanaBuscador(nombre);
        }

        private void btnBuscarAlumno_Click(object sender, EventArgs e)
        {
            string nombre = txtNombreAlumno.Text.Trim();

            if (nombre.Length < 2)
            {
                MessageBox.Show("Escribe al menos dos letras del nombre.");
                txtNombreAlumno.Focus();
                return;
            }

            _timerBuscador.Stop();
            MostrarVentanaBuscador(nombre);
        }

        private void MostrarVentanaBuscador(string nombre)
        {
            Form formularioPrincipal = FindForm();

            if (formularioPrincipal == null)
                return;

            if (_ventanaBuscador == null || _ventanaBuscador.IsDisposed)
            {
                _controlBuscador = new T_Buscar
                {
                    Dock = DockStyle.Fill
                };

                _controlBuscador.AlumnoSeleccionado +=
                    ControlBuscador_AlumnoSeleccionado;

                _controlBuscador.SolicitudCerrar +=
                    ControlBuscador_SolicitudCerrar;

                _ventanaBuscador = new Form
                {
                    Text = "Buscar alumno",
                    FormBorderStyle = FormBorderStyle.FixedToolWindow,
                    StartPosition = FormStartPosition.Manual,
                    ShowInTaskbar = false,
                    KeyPreview = true,
                    ClientSize = new Size(560, 280)
                };

                _ventanaBuscador.Controls.Add(_controlBuscador);

                _ventanaBuscador.KeyDown += (s, e) =>
                {
                    if (e.KeyCode == Keys.Escape)
                    {
                        e.Handled = true;
                        CerrarVentanaBuscador();
                    }
                };

                _ventanaBuscador.FormClosed += (s, e) =>
                {
                    _ventanaBuscador = null;
                    _controlBuscador = null;
                };
            }

            _ventanaBuscador.Location = txtNombreAlumno.PointToScreen(
                new Point(0, txtNombreAlumno.Height));

            if (!_ventanaBuscador.Visible)
                _ventanaBuscador.Show(formularioPrincipal);

            _controlBuscador.BuscarPorNombre(nombre);
        }

        private void ControlBuscador_AlumnoSeleccionado(
            object sender,
            AlumnoSeleccionadoEventArgs e)
        {
            _seleccionandoAlumno = true;

            try
            {
                _studentIdSeleccionado = e.StudentId;
                //txtAlumnoId.Text = e.StudentId.ToString();
                txtNombreAlumno.Text = e.StudentName;
            }
            finally
            {
                _seleccionandoAlumno = false;
            }

            CerrarVentanaBuscador();
            cmbTipoAlumno.Focus();
        }

        private void ControlBuscador_SolicitudCerrar(object sender, EventArgs e)
        {
            CerrarVentanaBuscador();
        }

        private void CerrarVentanaBuscador()
        {
            if (_ventanaBuscador != null && !_ventanaBuscador.IsDisposed)
                _ventanaBuscador.Close();
        }

        //private void txtAlumnoId_KeyPress(object sender, KeyPressEventArgs e)
        //{
        //    if (e.KeyChar != (char)Keys.Enter)
        //        return;

        //    e.Handled = true;

        //    if (!int.TryParse(txtAlumnoId.Text.Trim(), out int studentId) ||
        //        studentId <= 0)
        //    {
        //        _studentIdSeleccionado = null;
        //        MessageBox.Show("Ingresa un ID de alumno válido.");
        //        txtAlumnoId.Focus();
        //        return;
        //    }

        //    try
        //    {
        //        DataSet ds = DbDataOperations.ExecuteProcedure(
        //            CISOFTDataOperations.Database.Connection.NewCiSoft(),
        //            "dbo.NewCiSoft_SearchStudent",
        //            new SqlParameter("@StudentId", SqlDbType.Int)
        //            {
        //                Value = studentId
        //            },
        //            new SqlParameter("@StudentName", SqlDbType.VarChar, 100)
        //            {
        //                Value = DBNull.Value
        //            });

        //        if (ds == null || ds.Tables.Count == 0 ||
        //            ds.Tables[0].Rows.Count == 0)
        //        {
        //            _studentIdSeleccionado = null;
        //            txtNombreAlumno.Clear();
        //            MessageBox.Show("No se encontró un alumno con ese ID.");
        //            return;
        //        }

        //        DataRow alumno = ds.Tables[0].Rows[0];

        //        _seleccionandoAlumno = true;

        //        try
        //        {
        //            _studentIdSeleccionado =
        //                Convert.ToInt32(alumno["StudentId"]);

        //            txtAlumnoId.Text =
        //                _studentIdSeleccionado.Value.ToString();

        //            txtNombreAlumno.Text =
        //                Convert.ToString(alumno["StudentName"]);
        //        }
        //        finally
        //        {
        //            _seleccionandoAlumno = false;
        //        }

        //        CerrarVentanaBuscador();
        //        cmbTipoAlumno.Focus();
        //    }
        //    catch (Exception ex)
        //    {
        //        _studentIdSeleccionado = null;

        //        MessageBox.Show(
        //            "No se pudo buscar al alumno: " + ex.Message,
        //            "Error",
        //            MessageBoxButtons.OK,
        //            MessageBoxIcon.Error);
        //    }
        //}

        #endregion

        #region Factura y pago

        private void txtFacturaSTGPlus_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar == (char)Keys.Enter)
            {
                e.Handled = true;
                BuscarDocumentoTotal();
            }
        }

        private void BuscarDocumentoTotal()
        {
            string documento = txtFacturaSTGPlus.Text.Trim();

            if (string.IsNullOrWhiteSpace(documento))
            {
                MessageBox.Show("Escribe el número de factura.");
                return;
            }

            try
            {
                DataSet ds = DbDataOperations.ExecuteProcedure(
                    CISOFTDataOperations.Database.Connection.NewCiSoft(),
                    "dbo.NewCiSoft_TotalPaymentByDocumentNumber",
                    new SqlParameter("@DocumentNumber", SqlDbType.VarChar, 50)
                    {
                        Value = documento
                    });

                if (ds == null || ds.Tables.Count == 0 ||
                    ds.Tables[0].Rows.Count == 0 ||
                    ds.Tables[0].Rows[0]["TotalFactura"] == DBNull.Value)
                {
                    _saldoDisponibleFactura = 0;
                    txtClientId.Clear();
                    txtMontoDisponible.Clear();
                    ActualizarVistaPreviaPago();

                    MessageBox.Show("No se encontró una factura válida.");
                    return;
                }

                DataRow fila = ds.Tables[0].Rows[0];
                decimal totalFactura = Convert.ToDecimal(fila["TotalFactura"]);

                _saldoDisponibleFactura =
                    ds.Tables[0].Columns.Contains("SaldoDisponible") &&
                    fila["SaldoDisponible"] != DBNull.Value
                        ? Convert.ToDecimal(fila["SaldoDisponible"])
                        : totalFactura;

                txtClientId.Text = fila["ClientId"] == DBNull.Value
                    ? ""
                    : Convert.ToString(fila["ClientId"]);

                txtMontoDisponible.Text =
                    _saldoDisponibleFactura.ToString(
                        "C2",
                        CultureInfo.CurrentCulture);

                ActualizarVistaPreviaPago();

                // Si tienes un TextBox para el total original de factura,
                // asigna aquí: txtNombreRealDelControl.Text = totalFactura.ToString("C2");
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "No se pudo consultar la factura: " + ex.Message,
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void txtNombreAlumno_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar != (char)Keys.Enter)
                return;

            e.Handled = true;
            _timerBuscador.Stop();

            string texto = txtNombreAlumno.Text.Trim();

            if (int.TryParse(texto, out int studentId))
            {
                if (studentId <= 0)
                {
                    MessageBox.Show("El ID debe ser mayor que cero.");
                    return;
                }

                BuscarAlumnoPorId(studentId);
            }
            else if (texto.Length >= 2)
            {
                MostrarVentanaBuscador(texto);
            }
        }

        private void BuscarAlumnoPorId(int studentId)
        {
            try
            {
                DataSet ds = DbDataOperations.ExecuteProcedure(
                    CISOFTDataOperations.Database.Connection.NewCiSoft(),
                    "dbo.NewCiSoft_SearchStudent",
                    new SqlParameter("@StudentId", SqlDbType.Int)
                    {
                        Value = studentId
                    },
                    new SqlParameter("@StudentName", SqlDbType.VarChar, 100)
                    {
                        Value = DBNull.Value
                    });

                if (ds == null ||
                    ds.Tables.Count == 0 ||
                    ds.Tables[0].Rows.Count == 0)
                {
                    _studentIdSeleccionado = null;
                    MessageBox.Show("No se encontró un alumno con ese ID.");
                    return;
                }

                DataRow alumno = ds.Tables[0].Rows[0];

                _seleccionandoAlumno = true;
                try
                {
                    _studentIdSeleccionado = Convert.ToInt32(alumno["StudentId"]);
                    txtNombreAlumno.Text = Convert.ToString(alumno["StudentName"]);
                }
                finally
                {
                    _seleccionandoAlumno = false;
                }

                CerrarVentanaBuscador();
                cmbTipoAlumno.Focus();
            }
            catch (Exception ex)
            {
                _studentIdSeleccionado = null;

                MessageBox.Show(
                    "No se pudo buscar al alumno: " + ex.Message,
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void ActualizarVistaPreviaPago()
        {
            _importeAplicarVistaPrevia =
                Math.Min(_totalInscripcion, _saldoDisponibleFactura);

            txtPagoCurso.Text =
                _importeAplicarVistaPrevia.ToString(
                    "C2",
                    CultureInfo.CurrentCulture);

            txtBalanceCurso.Text =
                (_totalInscripcion - _importeAplicarVistaPrevia).ToString(
                    "C2",
                    CultureInfo.CurrentCulture);
        }

        private void btnGuardar_Click(object sender, EventArgs e)
        {
            if (!_studentIdSeleccionado.HasValue ||
                _studentIdSeleccionado.Value <= 0)
            {
                MessageBox.Show("Busca y selecciona un alumno antes de guardar.");
                return;
            }

            if (!int.TryParse(
                    Convert.ToString(cmbTipoAlumno.SelectedValue),
                    out int studentTypeId) ||
                studentTypeId <= 0)
            {
                MessageBox.Show("Selecciona el tipo de alumno.");
                return;
            }

            if (!int.TryParse(
                    Convert.ToString(cmbCurso.SelectedValue),
                    out int groupId) ||
                groupId <= 0)
            {
                MessageBox.Show("Selecciona el grupo.");
                return;
            }

            if (_session == null || _session.UserId <= 0)
            {
                MessageBox.Show("No se pudo identificar al usuario de la sesión.");
                return;
            }

            string documento = txtFacturaSTGPlus.Text.Trim();

            try
            {
                DataSet ds = DbDataOperations.ExecuteProcedure(
                    CISOFTDataOperations.Database.Connection.NewCiSoft(),
                    "dbo.NewCiSoft_RegisterEnrollmentWithPayment",
                    new SqlParameter("@StudentId", SqlDbType.Int)
                    {
                        Value = _studentIdSeleccionado.Value
                    },
                    new SqlParameter("@StudentTypeId", SqlDbType.Int)
                    {
                        Value = studentTypeId
                    },
                    new SqlParameter("@GroupId", SqlDbType.Int)
                    {
                        Value = groupId
                    },
                    new SqlParameter("@DocumentNumber", SqlDbType.VarChar, 50)
                    {
                        Value = string.IsNullOrWhiteSpace(documento)
                            ? (object)DBNull.Value
                            : documento
                    },
                    new SqlParameter("@UserId", SqlDbType.Int)
                    {
                        Value = _session.UserId
                    },
                    new SqlParameter("@WarehouseID", SqlDbType.Int)
                    {
                        Value = 20
                    });

                if (ds == null || ds.Tables.Count == 0 ||
                    ds.Tables[0].Rows.Count == 0)
                {
                    MessageBox.Show("No se recibió confirmación del registro.");
                    return;
                }

                DataRow resultado = ds.Tables[0].Rows[0];

                lblNoInscripcion.Text =
                    Convert.ToString(resultado["InscriptionId"]);

                txtClientId.Text =
                    resultado["ClientId"] == DBNull.Value
                        ? ""
                        : Convert.ToString(resultado["ClientId"]);

                txtPagoCurso.Text =
                    Convert.ToDecimal(resultado["ImporteAplicado"])
                        .ToString("C2", CultureInfo.CurrentCulture);

                txtBalanceCurso.Text =
                    Convert.ToDecimal(resultado["SaldoInscripcion"])
                        .ToString("C2", CultureInfo.CurrentCulture);

                object saldoFactura = resultado["SaldoDisponibleFactura"];

                txtMontoDisponible.Text =
                    saldoFactura == DBNull.Value
                        ? ""
                        : Convert.ToDecimal(saldoFactura)
                            .ToString("C2", CultureInfo.CurrentCulture);

                MessageBox.Show(
                    Convert.ToString(resultado["Mensaje"]),
                    "Inscripción",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "No se pudo guardar la inscripción: " + ex.Message,
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        #endregion

        private void btnSalir_Click(object sender, EventArgs e)
        {
            BackRequested?.Invoke(this, EventArgs.Empty);
        }
    }
}