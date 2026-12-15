using Microsoft.Data.SqlClient;
using System;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using System.Drawing.Drawing2D;
using DbDataOperations = CISOFTDataOperations.Database.DataOperations;
using UserSession = CISOFTDataOperations.Security.UserSession;

namespace CISOFTNEW
{
    public partial class Op_EnrollmentsDirectory : UserControl
    {
        private UserSession _session;
        private int? _studentIdSeleccionado;
        private readonly System.Windows.Forms.Timer _timerBuscador = new System.Windows.Forms.Timer();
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
        int ModoInscripcion;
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

            RedondearPanel(pnlEstatusInscripcion, 10);
        }

        private void Op_EnrollmentsDirectory_Load(object sender, EventArgs e)
        {
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime || (Site?.DesignMode ?? false))
            {
                return;
            }

            _inicializado = true;

            // Evita que un evento quede conectado dos veces.
            txtNombreAlumno.TextChanged -= txtNombreAlumno_TextChanged;
            txtNombreAlumno.TextChanged += txtNombreAlumno_TextChanged;

            txtAlumnoId.TextChanged -= txtAlumnoId_TextChanged;
            txtAlumnoId.TextChanged += txtAlumnoId_TextChanged;

            txtAlumnoId.KeyPress -= txtAlumnoId_KeyPress;
            txtAlumnoId.KeyPress += txtAlumnoId_KeyPress;

            txtFacturaSTGPlus.KeyPress -= txtFacturaSTGPlus_KeyPress;
            txtFacturaSTGPlus.KeyPress += txtFacturaSTGPlus_KeyPress;

            cmbTipoAlumno.SelectedIndexChanged -= cmbTipoAlumno_SelectedIndexChanged;
            cmbTipoAlumno.SelectedIndexChanged += cmbTipoAlumno_SelectedIndexChanged;

            cmbCurso.SelectedIndexChanged -= cmbCurso_SelectedIndexChanged;
            cmbCurso.SelectedIndexChanged += cmbCurso_SelectedIndexChanged;

            cmbEtapa.SelectedIndexChanged -= cmbEtapa_SelectedIndexChanged;
            cmbEtapa.SelectedIndexChanged += cmbEtapa_SelectedIndexChanged;

            btnBuscarInscripcion.Click -= btnBuscarInscripcion_Click;
            btnBuscarInscripcion.Click += btnBuscarInscripcion_Click;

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

            CrearAvisosAlumno();
            CargarTiposAlumnos();
            CargarGrupos();
            CargarEtapas();
            CargarNiveles();
            CargarSalones();
        }

        #region Avisos del alumno (adeudo y calificación perfecta)

        private const string TipoDescuentoEspecial = "Descuento Especial";
        private const string TipoEmpleado = "Empleado";

        private Label lblDescuentoPerfecto;
        private Label lblAvisoAdeudo;
        private bool _calificacionPerfecta;

        /// <summary>
        /// Leyenda amarilla debajo de Tipo de alumno y aviso de adeudo en el panel de pago.
        /// Se crean aquí y no en el diseñador para no mover el acomodo de la pantalla.
        /// </summary>
        private void CrearAvisosAlumno()
        {
            if (lblDescuentoPerfecto != null)
                return;

            lblDescuentoPerfecto = new Label
            {
                AutoSize = false,
                Location = new Point(380, 81),
                Size = new Size(476, 22),
                BackColor = Color.FromArgb(255, 241, 179),
                ForeColor = Color.FromArgb(122, 89, 0),
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(6, 0, 0, 0),
                Text = "El alumno tuvo calificación perfecta, por lo tanto es descuento especial",
                Visible = false
            };
            pnlDatosInscripcionInterno.Controls.Add(lblDescuentoPerfecto);
            lblDescuentoPerfecto.BringToFront();

            lblAvisoAdeudo = new Label
            {
                AutoSize = false,
                Location = new Point(13, 312),
                Size = new Size(405, 40),
                ForeColor = Color.FromArgb(156, 98, 0),
                Font = new Font("Segoe UI", 9F),
                TextAlign = ContentAlignment.TopLeft,
                Visible = false
            };
            pnlDatosPago1.Controls.Add(lblAvisoAdeudo);
            lblAvisoAdeudo.BringToFront();
        }

        private void OcultarAvisosAlumno()
        {
            _calificacionPerfecta = false;

            if (lblDescuentoPerfecto != null)
                lblDescuentoPerfecto.Visible = false;

            if (lblAvisoAdeudo != null)
                lblAvisoAdeudo.Visible = false;
        }

        /// <summary>
        /// Al elegir al alumno: revisa su último periodo cerrado. Si quedó debiendo, lo avisa. Si su
        /// grupo está marcado como evaluado y tuvo calificación perfecta (100 % en todas las columnas,
        /// incluida la asistencia), elige Descuento Especial (salvo que sea Empleado); se puede cambiar.
        /// </summary>
        private void RevisarAlumnoParaInscripcion(int studentId)
        {
            OcultarAvisosAlumno();

            if (studentId <= 0)
                return;

            string sql = $@"
                DECLARE @StudentId INT = {studentId};
                DECLARE @PeriodId INT =
                    (SELECT TOP 1 PeriodId
                     FROM dbo.AcademicPeriod
                     WHERE ClosedDate IS NOT NULL
                       AND RemovedDate IS NULL
                     ORDER BY ClosedDate DESC);

                SELECT P.PeriodCode,
                       (SELECT ISNULL(SUM(I.Balance), 0)
                        FROM dbo.Inscriptions AS I
                        INNER JOIN dbo.Groups AS G ON G.GroupId = I.GroupId
                        WHERE I.StudentId = @StudentId
                          AND G.PeriodId = @PeriodId
                          AND ISNULL(I.Status, 0) <> 3
                          AND I.Balance > 0) AS Adeudo,
                       U.GroupId,
                       CAST(CASE WHEN E.FinalizedDate IS NOT NULL THEN 1 ELSE 0 END AS BIT) AS Evaluado,
                       ST.Description AS TipoActual
                FROM dbo.Students AS S
                LEFT JOIN dbo.StudentTypes AS ST ON ST.StudentTypeId = S.StudentTypeId
                LEFT JOIN dbo.AcademicPeriod AS P ON P.PeriodId = @PeriodId
                OUTER APPLY (SELECT TOP 1 I.GroupId
                             FROM dbo.Inscriptions AS I
                             INNER JOIN dbo.Groups AS G ON G.GroupId = I.GroupId
                             WHERE I.StudentId = @StudentId
                               AND G.PeriodId = @PeriodId
                               AND ISNULL(I.Status, 0) <> 3
                             ORDER BY I.InscriptionDate DESC, I.InscriptionId DESC) AS U
                LEFT JOIN dbo.NewCisoft_EvaluationGroups AS E ON E.GroupId = U.GroupId
                WHERE S.StudentId = @StudentId;";

            try
            {
                DataSet ds = DbDataOperations.GetData(
                    CISOFTDataOperations.Database.Connection.NewCiSoft(),
                    sql);

                if (ds == null ||
                    ds.Tables.Count == 0 ||
                    ds.Tables[0].Rows.Count == 0)
                    return;

                DataRow fila = ds.Tables[0].Rows[0];

                decimal adeudo = LeerDecimal(fila["Adeudo"]) ?? 0m;

                if (adeudo > 0)
                {
                    lblAvisoAdeudo.Text =
                        "Este alumno debe "
                        + adeudo.ToString("C2", CultureInfo.CurrentCulture)
                        + " de su periodo pasado ("
                        + Convert.ToString(fila["PeriodCode"])
                        + ").";
                    lblAvisoAdeudo.Visible = true;
                }

                bool evaluado =
                    fila["Evaluado"] != DBNull.Value &&
                    Convert.ToBoolean(fila["Evaluado"]);

                if (!evaluado || fila["GroupId"] == DBNull.Value)
                    return;

                var calificaciones = new Servicios.ServicioEvaluaciones()
                    .Calificaciones(Convert.ToInt32(fila["GroupId"]));

                var alumno = calificaciones.Alumnos
                    .FirstOrDefault(a => a.Alumno.Id == studentId);

                if (alumno == null ||
                    !calificaciones.CalificacionPerfecta(alumno))
                    return;

                _calificacionPerfecta = true;

                string tipoActual = Convert.ToString(fila["TipoActual"])?.Trim() ?? "";

                if (string.Equals(tipoActual, TipoEmpleado, StringComparison.OrdinalIgnoreCase))
                    return;

                SeleccionarTipoPorNombre(TipoDescuentoEspecial);
                ActualizarLeyendaDescuento();
            }
            catch (Exception ex)
            {
                // Solo son avisos: si fallan, la inscripción se captura igual
                System.Diagnostics.Debug.WriteLine(
                    "No se pudieron revisar los avisos del alumno: " + ex.Message);
            }
        }

        private void SeleccionarTipoPorNombre(string descripcion)
        {
            if (cmbTipoAlumno.DataSource is not DataTable tipos)
                return;

            foreach (DataRow tipo in tipos.Rows)
            {
                if (string.Equals(
                        Convert.ToString(tipo["Description"])?.Trim(),
                        descripcion,
                        StringComparison.OrdinalIgnoreCase))
                {
                    cmbTipoAlumno.SelectedValue = tipo["StudentTypeId"];
                    return;
                }
            }
        }

        /// <summary>La leyenda amarilla se ve solo mientras el tipo elegido sea Descuento Especial.</summary>
        private void ActualizarLeyendaDescuento()
        {
            if (lblDescuentoPerfecto == null)
                return;

            bool esDescuento =
                cmbTipoAlumno.SelectedItem is DataRowView fila &&
                string.Equals(
                    Convert.ToString(fila["Description"])?.Trim(),
                    TipoDescuentoEspecial,
                    StringComparison.OrdinalIgnoreCase);

            lblDescuentoPerfecto.Visible = _calificacionPerfecta && esDescuento;
        }

        #endregion Avisos del alumno (adeudo y calificación perfecta)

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
                DataSet ds = DbDataOperations.GetData(CISOFTDataOperations.Database.Connection.NewCiSoft(), sql);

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
                DataSet ds = DbDataOperations.GetData(CISOFTDataOperations.Database.Connection.NewCiSoft(), sql);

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

        #endregion Cargar combos

        #region Selecciones de tipo y grupo

        private void cmbTipoAlumno_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_cargandoInscripcion || _cargandoGrupos)
                return;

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

            ActualizarLeyendaDescuento();
            ActualizarVistaPreviaPago();
        }
        private void cmbCurso_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_cargandoInscripcion || _cargandoGrupos)
                return;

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
            if (_cargandoInscripcion || _cargandoGrupos)
                return;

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

        #endregion Selecciones de tipo y grupo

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

            bool idValido = int.TryParse(txtAlumnoId.Text.Trim(), out int studentId) && studentId > 0;

            if (ModoInscripcion == 0)
                btnBuscarInscripcion.Enabled = idValido;
            else
                btnBuscarInscripcion.Enabled = false;
        }
        private void TimerBuscador_Tick(object sender, EventArgs e)
        {
            _timerBuscador.Stop();

            string nombre = txtNombreAlumno.Text.Trim();

            if (nombre.Length >= 2)
                MostrarVentanaBuscador(nombre);
        }
        private bool _cargandoInscripcion;
        private void btnBuscarInscripcion_Click(object sender, EventArgs e)
        {
            if (!int.TryParse(txtAlumnoId.Text.Trim(), out int studentId) ||
    studentId <= 0)
            {
                MessageBox.Show("Escribe un ID de alumno válido.");
                txtAlumnoId.Focus();
                return;
            }

            try
            {
                DataSet ds = DbDataOperations.ExecuteProcedure(
                    CISOFTDataOperations.Database.Connection.NewCiSoft(),
                    "dbo.NewCiSoft_GetInscriptionByStudent",
                    new SqlParameter("@StudentId", SqlDbType.Int)
                    {
                        Value = studentId
                    });

                if (ds == null ||
                    ds.Tables.Count == 0 ||
                    ds.Tables[0].Rows.Count == 0)
                {
                    MessageBox.Show(
                        "No se encontró una inscripción para ese alumno.",
                        "Consulta",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);

                    LimpiarDatosInscripcion();
                    return;
                }

                OcultarAvisosAlumno();
                CargarDatosInscripcion(ds.Tables[0].Rows[0]);
                EstablecerModoSoloLectura();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "No se pudo consultar la inscripción: " + ex.Message,
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }
        private void LimpiarPantalla()
        {

            txtNombreAlumno.Clear();
            txtNoInscripcion.Clear();
            lblNoInscripcion.Text = "";
            lblEstadoInscripcion.Text = "";
            lblEstadoCaptura.Text = "";
            lblCicloEscolar.Text = "";

            txtTeacherName.Clear();
            txtHorarioCurso.Clear();

            _totalInscripcion = 0m;
            txtCostoCurso.Clear();
            txtPagoCurso.Clear();
            txtBalanceCurso.Clear();
            OcultarAvisosAlumno();

            SeleccionarIndiceInicial(cmbTipoAlumno);
            SeleccionarIndiceInicial(cmbCurso);
            SeleccionarIndiceInicial(cmbEtapa);
            SeleccionarIndiceInicial(cmbNivel);
            SeleccionarIndiceInicial(cmbSalon);

            dtpInicioCurso.Value = DateTime.Today;
            dtpFecInscripcion.Value = DateTime.Today;
            dtActualizacion.Value = DateTime.Today;
        }
        private void LimpiarDatosInscripcion()
        {
            _cargandoInscripcion = true;

            try
            {
                _studentIdSeleccionado = null;

                txtNombreAlumno.Clear();
                txtNoInscripcion.Clear();
                lblNoInscripcion.Text = "";
                lblEstadoInscripcion.Text = "";
                lblEstadoCaptura.Text = "";
                lblCicloEscolar.Text = "";

                txtTeacherName.Clear();
                txtHorarioCurso.Clear();

                _totalInscripcion = 0m;
                txtCostoCurso.Clear();
                txtPagoCurso.Clear();
                txtBalanceCurso.Clear();
                OcultarAvisosAlumno();

                SeleccionarIndiceInicial(cmbTipoAlumno);
                SeleccionarIndiceInicial(cmbCurso);
                SeleccionarIndiceInicial(cmbEtapa);
                SeleccionarIndiceInicial(cmbNivel);
                SeleccionarIndiceInicial(cmbSalon);

                dtpInicioCurso.Value = DateTime.Today;
                dtpFecInscripcion.Value = DateTime.Today;
                dtActualizacion.Value = DateTime.Today;
            }
            finally
            {
                _cargandoInscripcion = false;
            }

            EstablecerModoEdicion();
        }
        private static void SeleccionarIndiceInicial(ComboBox combo)
        {
            combo.SelectedIndex = combo.Items.Count > 0 ? 0 : -1;
        }
        private void EstablecerModoEdicion()
        {
            txtAlumnoId.Enabled = true;
            btnBuscarInscripcion.Enabled = int.TryParse(txtAlumnoId.Text.Trim(), out int studentId) && studentId > 0;

            txtNombreAlumno.Enabled = true;
            txtNoInscripcion.Enabled = false;
            txtTeacherName.Enabled = false;
            txtHorarioCurso.Enabled = false;

            cmbTipoAlumno.Enabled = true;
            cmbCurso.Enabled = true;
            cmbEtapa.Enabled = true;
            cmbNivel.Enabled = true;
            cmbSalon.Enabled = true;

            dtpInicioCurso.Enabled = true;
            dtpFecInscripcion.Enabled = true;
            dtActualizacion.Enabled = false;

            txtCostoCurso.Enabled = false;
            txtPagoCurso.Enabled = true;
            txtBalanceCurso.Enabled = false;

            btnGuardar.Enabled = true;
        }
        private void CargarDatosInscripcion(DataRow fila)
        {
            _cargandoInscripcion = true;

            try
            {
                _studentIdSeleccionado = Convert.ToInt32(fila["StudentId"]);
                txtAlumnoId.Text = _studentIdSeleccionado.Value.ToString();
                txtNombreAlumno.Text = Convert.ToString(fila["StudentName"]);

                txtNoInscripcion.Text = Convert.ToString(fila["InscriptionId"]);
                lblNoInscripcion.Text = Convert.ToString(fila["InscriptionId"]);

                SeleccionarValorCombo(cmbTipoAlumno, fila["StudentTypeId"]);
                SeleccionarValorCombo(cmbCurso, fila["GroupId"]);
                SeleccionarValorCombo(cmbEtapa, fila["PeriodId"]);
                SeleccionarValorCombo(cmbNivel, fila["LevelId"]);
                SeleccionarValorCombo(cmbSalon, fila["ClassroomId"]);

                // El SP devuelve el total histórico de la inscripción.
                decimal total = Convert.ToDecimal(fila["Total"]);
                decimal saldo = fila["Balance"] == DBNull.Value
                    ? 0m
                    : Convert.ToDecimal(fila["Balance"]);

                _totalInscripcion = total;
                txtCostoCurso.Text = total.ToString("C2", CultureInfo.CurrentCulture);
                txtBalanceCurso.Text = saldo.ToString("C2", CultureInfo.CurrentCulture);
                txtPagoCurso.Text = (total - saldo).ToString("C2", CultureInfo.CurrentCulture);

                txtTeacherName.Text = Convert.ToString(fila["TeacherName"]);
                txtHorarioCurso.Text =
                    $"{ObtenerHora(fila, "StarTime")} - {ObtenerHora(fila, "EndTime")}";

                AsignarFecha(dtpInicioCurso, fila["StartDate"]);
                AsignarFecha(dtpFecInscripcion, fila["InscriptionDate"]);
                AsignarFecha(dtActualizacion, fila["LastUpdate"]);

                MostrarEstadoInscripcion(fila["Status"]);
                MostrarEstadoCaptura(fila["StatusCapture"]);

                // Datos del cliente y la factura de la inscripción.
                txtClientId.Text = ValorComoTexto(fila["ClientId"]);
                txtFacturaSTGPlus.Text = ValorComoTexto(fila["DocumentNumber"]);

                txtMontoOriginal.Text =
                    FormatearMoneda(fila["SaldoOriginalFactura"]);

                txtMontoUtilizado.Text =
                    FormatearMoneda(fila["SaldoFacturaUtilizado"]);

                txtMontoDisponible.Text =
                    FormatearMoneda(fila["SaldoFacturaDisponible"]);

                // Importe aplicado a esta inscripción y saldo pendiente.
                txtPagoCurso.Text =
                    FormatearMoneda(fila["ImporteAplicadoInscripcion"]);

                txtBalanceCurso.Text =
                    FormatearMoneda(fila["Balance"]);

                // Mantiene sincronizados los valores internos.
                _totalInscripcion = LeerDecimal(fila["Total"]) ?? 0m;
                _saldoDisponibleFactura =
                    LeerDecimal(fila["SaldoFacturaDisponible"]) ?? 0m;
                _importeAplicarVistaPrevia =
                    LeerDecimal(fila["ImporteAplicadoInscripcion"]) ?? 0m;

                // Muestra las etiquetas en lugar de los códigos numéricos.
                MostrarEstadoInscripcion(fila["Status"]);
                MostrarEstadoCaptura(fila["StatusCapture"]);

                // El evento del combo se omite mientras se cargan los datos.
                if (cmbEtapa.SelectedItem is DataRowView etapa)
                    lblCicloEscolar.Text = Convert.ToString(etapa["PeriodCode"]);
            }
            finally
            {
                _cargandoInscripcion = false;
            }
        }
        private static string ValorComoTexto(object valor)
        {
            return valor == null || valor == DBNull.Value
                ? ""
                : Convert.ToString(valor);
        }
        private static decimal? LeerDecimal(object valor)
        {
            if (valor == null || valor == DBNull.Value)
                return null;

            return Convert.ToDecimal(valor);
        }
        private static string FormatearMoneda(object valor)
        {
            decimal? importe = LeerDecimal(valor);

            return importe.HasValue
                ? importe.Value.ToString("C2", CultureInfo.CurrentCulture)
                : "";
        }
        private void MostrarEstadoInscripcion(object valor)
        {
            if (valor == null || valor == DBNull.Value ||
                !int.TryParse(Convert.ToString(valor), out int estado))
            {
                lblEstadoInscripcion.Text = "";
                return;
            }

            switch (estado)
            {
                case 0:
                    lblEstadoInscripcion.Text = "• Inactivo";
                    lblEstadoInscripcion.BackColor = Color.White;
                    lblEstadoInscripcion.ForeColor = Color.DarkGray;
                    break;
                case 1:
                    lblEstadoInscripcion.Text = "• Activo";
                    lblEstadoInscripcion.BackColor = Color.FromArgb(255, 248, 219);
                    lblEstadoInscripcion.ForeColor = Color.FromArgb(184, 134, 11);
                    break;

                case 2:
                    lblEstadoInscripcion.Text = "• Pagado";
                    lblEstadoInscripcion.BackColor = Color.FromArgb(225, 245, 230);
                    lblEstadoInscripcion.ForeColor = Color.FromArgb(25, 135, 84);
                    break;

                case 3:
                    lblEstadoInscripcion.Text = "• Cancelado";
                    lblEstadoInscripcion.BackColor = Color.FromArgb(255, 230, 230);
                    lblEstadoInscripcion.ForeColor = Color.FromArgb(220, 53, 69);
                    break;

                default:
                    lblEstadoInscripcion.Text = "";
                    lblEstadoInscripcion.BackColor = Color.Transparent;
                    lblEstadoInscripcion.ForeColor = Color.Black;
                    break;
            }
        }
        private void MostrarEstadoCaptura(object valor)
        {
            bool guardado =
                valor != null &&
                valor != DBNull.Value &&
                int.TryParse(Convert.ToString(valor), out int estadoCaptura) &&
                estadoCaptura == 2;

            lblEstadoCaptura.Text = guardado ? "Guardado y capturado" : "";

            // Fondo transparente para que se vea el color del panel que está detrás.
            lblEstadoCaptura.BackColor = Color.Transparent;
            lblEstadoCaptura.ForeColor = guardado ? Color.White : Color.Black;
        }
        private static void SeleccionarValorCombo(ComboBox combo, object valor)
        {
            if (valor == null || valor == DBNull.Value)
            {
                combo.SelectedIndex = combo.Items.Count > 0 ? 0 : -1;
                return;
            }

            combo.SelectedValue = valor;

            if (combo.SelectedIndex < 0 && combo.Items.Count > 0)
                combo.SelectedIndex = 0;
        }
        private static void AsignarFecha(
            Guna.UI2.WinForms.Guna2DateTimePicker control,
            object valor)
        {
            if (valor != null && valor != DBNull.Value)
                control.Value = Convert.ToDateTime(valor);
        }
        private static string ObtenerHora(DataRow fila, string columna)
        {
            if (fila.IsNull(columna))
                return "";

            object valor = fila[columna];

            if (valor is TimeSpan hora)
                return DateTime.Today.Add(hora).ToString(
                    "hh:mm tt",
                    CultureInfo.CurrentCulture);

            if (valor is DateTime fechaHora)
                return fechaHora.ToString("hh:mm tt", CultureInfo.CurrentCulture);

            return Convert.ToString(valor);
        }
        private void EstablecerModoSoloLectura()
        {
            // Se mantienen activos para buscar otro alumno.
            txtAlumnoId.Enabled = true;
            btnBuscarInscripcion.Enabled = true;

            txtNombreAlumno.Enabled = true;
            txtNoInscripcion.Enabled = false;
            txtTeacherName.Enabled = false;
            txtHorarioCurso.Enabled = false;

            cmbTipoAlumno.Enabled = false;
            cmbCurso.Enabled = false;
            cmbEtapa.Enabled = false;
            cmbNivel.Enabled = false;
            cmbSalon.Enabled = false;

            dtpInicioCurso.Enabled = false;
            dtpFecInscripcion.Enabled = false;
            dtActualizacion.Enabled = false;

            txtCostoCurso.Enabled = false;
            txtPagoCurso.Enabled = false;
            txtBalanceCurso.Enabled = false;

            btnGuardar.Enabled = false;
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
                txtAlumnoId.Text = e.StudentId.ToString();
                txtNombreAlumno.Text = e.StudentName;
            }
            finally
            {
                _seleccionandoAlumno = false;
            }

            CerrarVentanaBuscador();
            RevisarAlumnoParaInscripcion(e.StudentId);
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
        private void txtAlumnoId_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar != (char)Keys.Enter)
                return;

            e.Handled = true;

            if (!int.TryParse(txtAlumnoId.Text.Trim(), out int studentId) ||
                studentId <= 0)
            {
                _studentIdSeleccionado = null;
                MessageBox.Show("Ingresa un ID de alumno válido.");
                txtAlumnoId.Focus();
                return;
            }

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

                if (ds == null || ds.Tables.Count == 0 ||
                    ds.Tables[0].Rows.Count == 0)
                {
                    _studentIdSeleccionado = null;
                    txtNombreAlumno.Clear();
                    MessageBox.Show("No se encontró un alumno con ese ID.");
                    return;
                }

                DataRow alumno = ds.Tables[0].Rows[0];

                _seleccionandoAlumno = true;

                try
                {
                    _studentIdSeleccionado =
                        Convert.ToInt32(alumno["StudentId"]);

                    txtAlumnoId.Text =
                        _studentIdSeleccionado.Value.ToString();

                    txtNombreAlumno.Text =
                        Convert.ToString(alumno["StudentName"]);
                }
                finally
                {
                    _seleccionandoAlumno = false;
                }

                CerrarVentanaBuscador();
                RevisarAlumnoParaInscripcion(_studentIdSeleccionado.Value);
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

        #endregion Búsqueda y selección del alumno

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
                return;

            try
            {
                DataSet ds = DbDataOperations.ExecuteProcedure(
                    CISOFTDataOperations.Database.Connection.NewCiSoft(),
                    "dbo.NewCiSoft_TotalPaymentByDocumentNumber",
                    new SqlParameter("@DocumentNumber", SqlDbType.VarChar, 50)
                    {
                        Value = documento
                    });

                if (ds == null ||
                    ds.Tables.Count == 0 ||
                    ds.Tables[0].Rows.Count == 0)
                {
                    LimpiarDatosFactura();
                    return;
                }

                DataRow fila = ds.Tables[0].Rows[0];

                if (fila["TotalFactura"] == DBNull.Value)
                {
                    LimpiarDatosFactura();
                    MessageBox.Show("No se encontró una factura válida.");
                    return;
                }

                decimal totalFactura = Convert.ToDecimal(fila["TotalFactura"]);
                decimal totalAplicado = fila["TotalAplicado"] == DBNull.Value
                    ? 0m
                    : Convert.ToDecimal(fila["TotalAplicado"]);

                decimal saldoDisponible = fila["SaldoDisponible"] == DBNull.Value
                    ? 0m
                    : Convert.ToDecimal(fila["SaldoDisponible"]);

                txtMontoOriginal.Text = totalFactura.ToString("C2");
                txtMontoUtilizado.Text = totalAplicado.ToString("C2");
                txtMontoDisponible.Text = saldoDisponible.ToString("C2");

                txtClientId.Text = fila["ClientId"] == DBNull.Value
                    ? ""
                    : Convert.ToString(fila["ClientId"]);

                _saldoDisponibleFactura = saldoDisponible;
                ActualizarVistaPreviaPago();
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
        private void LimpiarDatosFactura()
        {
            txtMontoOriginal.Clear();
            txtMontoUtilizado.Clear();
            txtMontoDisponible.Clear();
            txtClientId.Clear();

            _saldoDisponibleFactura = 0;
            ActualizarVistaPreviaPago();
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
                RevisarAlumnoParaInscripcion(_studentIdSeleccionado.Value);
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

                ModoInscripcion = 0; // Modo de inscripción inactiva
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

        #endregion Factura y pago

        #region Botones de acción

        private void btnSalir_Click(object sender, EventArgs e)
        {
            BackRequested?.Invoke(this, EventArgs.Empty);
        }
        private void btnCancelar_Click(object sender, EventArgs e)
        {
            LimpiarPantalla();
            ModoInscripcion = 0; // Modo de inscripción inactiva
        }
        private void btnNuevaInscripcion_Click(object sender, EventArgs e)
        {
            ModoInscripcion = 1; // Modo de inscripción activa

            // HabilitarTextBox
            txtPagoCurso.Enabled = true;
            txtFacturaSTGPlus.Enabled = true;

            // Habilitar ComboBox
            cmbTipoAlumno.Enabled = true;
            cmbCurso.Enabled = true;

            // Habilitar Botones
            btnNuevaInscripcion.Enabled = false;
            btnGuardar.Enabled = true;
            btnCancelar.Enabled = true;
            btnAccionEliminar.Enabled = true;
            LimpiarPantalla();
            txtAlumnoId.Focus();
            lblEstadoCaptura.Text = "Registro en proceso";
        }

        #endregion Botones de acción

        #region Funciones varias

        private void RedondearPanel(Panel panel, int radio)
        {
            if (panel == null)
                return;

            void AplicarRedondeo(object sender, EventArgs e)
            {
                int ancho = panel.ClientSize.Width;
                int alto = panel.ClientSize.Height;

                if (ancho <= 0 || alto <= 0)
                    return;

                int diametro = Math.Min(radio * 2, Math.Min(ancho, alto));

                using (var ruta = new GraphicsPath())
                {
                    ruta.AddArc(0, 0, diametro, diametro, 180, 90);
                    ruta.AddArc(ancho - diametro, 0, diametro, diametro, 270, 90);
                    ruta.AddArc(
                        ancho - diametro,
                        alto - diametro,
                        diametro,
                        diametro,
                        0,
                        90);
                    ruta.AddArc(0, alto - diametro, diametro, diametro, 90, 90);
                    ruta.CloseFigure();

                    Region regionAnterior = panel.Region;
                    panel.Region = new Region(ruta);
                    regionAnterior?.Dispose();
                }
            }

            panel.Resize -= AplicarRedondeo;
            panel.Resize += AplicarRedondeo;
            AplicarRedondeo(panel, EventArgs.Empty);
        }

        #endregion Funciones varias
    }
}