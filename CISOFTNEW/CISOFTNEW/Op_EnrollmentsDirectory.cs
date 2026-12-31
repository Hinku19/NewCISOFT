using Microsoft.Data.SqlClient;
using System;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using System.Drawing.Drawing2D;
using System.Threading.Tasks;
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
        private bool _catalogosIniciados = false;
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

        // StudentTypes: "Descuento especial". "Iniciar periodo" se lo pone a la inscripción automática
        // de los alumnos con calificación perfecta (siempre es el 4).
        private const int TipoDescuentoEspecial = 4;

        // El diseñador necesita el constructor sin parámetros.
        public Op_EnrollmentsDirectory() : this(null)
        {
        }

        public Op_EnrollmentsDirectory(UserSession sesion)
        {
            InitializeComponent();
            _session = sesion;

            ConfigurarDisenoAdaptable();

            // Load se ejecuta al abrir el control, no al dibujarlo en el diseñador.
            Load += Op_EnrollmentsDirectory_Load;

            //RedondearPanel(pnlEstatusInscripcion, 10);
        }

        private void Op_EnrollmentsDirectory_Load(object sender, EventArgs e)
        {
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime ||
    (Site?.DesignMode ?? false))
                return;

            if (_catalogosIniciados)
                return;

            _catalogosIniciados = true;
            _inicializado = true;
            ConectarFlujo();
            RestablecerPantalla();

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

            BeginInvoke(new Action(CargarCatalogosIniciales));
            txtAlumnoId.Focus();
        }

        private async void CargarCatalogosIniciales()
        {
            if (IsDisposed || Disposing)
                return;

            try
            {
                CargarTiposAlumnos();

                await Task.Yield();
                if (IsDisposed || Disposing) return;

                CargarGrupos();

                await Task.Yield();
                if (IsDisposed || Disposing) return;

                CargarEtapas();

                await Task.Yield();
                if (IsDisposed || Disposing) return;

                CargarNiveles();

                await Task.Yield();
                if (IsDisposed || Disposing) return;

                CargarSalones();
            }
            catch (Exception ex)
            {
                if (IsDisposed || Disposing)
                    return;

                MessageBox.Show(
                    "No se pudieron cargar los catálogos: " + ex.Message,
                    "Inscripciones",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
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
            TipoAlumnoCambiado();
        }
        private void cmbCurso_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_cargandoInscripcion || _cargandoGrupos || ModoInscripcion == 0)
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
            lblEstadoCaptura.ForeColor = guardado ? Color.FromArgb(19, 64, 116) : Color.Black;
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

        private static void SeleccionarIndiceInicial(ComboBox combo)
        {
            combo.SelectedIndex = combo.Items.Count > 0 ? 0 : -1;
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

        private bool _cargandoInscripcion;
        private int? _inscripcionIdSeleccionada;
        private long? _enrollmentRowId;
        private int? _clientIdAlumno;
        private int? _clientIdFactura;
        private string _documentoValidado;
        private string _documentoHistorico;
        private decimal _pagadoAnterior;
        private int? _tipoOriginal;
        private decimal _totalOriginal;
        private decimal _saldoBase;
        private bool _actualizandoPago;

        private void ConectarFlujo()
        {
            txtNombreAlumno.KeyPress -= txtNombreAlumno_KeyPress;
            txtNombreAlumno.KeyPress += txtNombreAlumno_KeyPress;
            txtFacturaSTGPlus.TextChanged -= Factura_TextChanged;
            txtFacturaSTGPlus.TextChanged += Factura_TextChanged;
            txtPagoCurso.TextChanged -= Pago_TextChanged;
            txtPagoCurso.TextChanged += Pago_TextChanged;
            btnNuevaInscripcion.Click -= btnNuevaInscripcion_Click;
            btnNuevaInscripcion.Click += btnNuevaInscripcion_Click;
            btnCancelar.Click -= btnCancelar_Click;
            btnCancelar.Click += btnCancelar_Click;
            btnAccionEliminar.Click -= btnAccionEliminar_Click;
            btnAccionEliminar.Click += btnAccionEliminar_Click;
        }

        private void AplicarModo()
        {
            bool nuevo = ModoInscripcion == 1;
            bool editar = ModoInscripcion == 2;
            bool capturar = (nuevo || editar) && _studentIdSeleccionado.HasValue;
            bool buscarAlumno = ModoInscripcion == 0 || (nuevo && !_studentIdSeleccionado.HasValue);
            txtAlumnoId.Enabled = buscarAlumno;
            txtNombreAlumno.Enabled = buscarAlumno;
            btnBuscarInscripcion.Enabled = ModoInscripcion == 0 && _studentIdSeleccionado.HasValue;
            btnNuevaInscripcion.Enabled = ModoInscripcion == 0 || ModoInscripcion == 3;
            btnSalir.Enabled = true;
            cmbTipoAlumno.Enabled = capturar;
            cmbCurso.Enabled = capturar;
            cmbEtapa.Enabled = false;
            cmbNivel.Enabled = false;
            cmbSalon.Enabled = false;
            dtpInicioCurso.Enabled = false;
            dtpFecInscripcion.Enabled = false;
            dtActualizacion.Enabled = false;
            txtNoInscripcion.Enabled = false;
            txtTeacherName.Enabled = false;
            txtHorarioCurso.Enabled = false;
            txtClientId.Enabled = false;
            txtCostoCurso.Enabled = false;
            txtBalanceCurso.Enabled = false;
            txtMontoOriginal.Enabled = false;
            txtMontoUtilizado.Enabled = false;
            txtMontoDisponible.Enabled = false;
            txtFacturaSTGPlus.Enabled = capturar;
            txtPagoCurso.Enabled = capturar;
            btnGuardar.Enabled = capturar;
            btnCancelar.Enabled = ModoInscripcion != 0;
            btnAccionEliminar.Enabled = editar && _inscripcionIdSeleccionada.HasValue;
        }

        private void RestablecerPantalla()
        {
            _cargandoInscripcion = true;
            _seleccionandoAlumno = true;
            _timerBuscador.Stop();
            CerrarVentanaBuscador();
            try
            {
                ModoInscripcion = 0;
                MostrarAvisoPerfecta(false);
                _studentIdSeleccionado = null;
                _inscripcionIdSeleccionada = null;
                _enrollmentRowId = null;
                _clientIdAlumno = null;
                _clientIdFactura = null;
                _documentoValidado = null;
                _documentoHistorico = null;
                _pagadoAnterior = 0;
                _tipoOriginal = null;
                _totalOriginal = 0;
                _saldoBase = _totalInscripcion = _saldoDisponibleFactura = 0;
                _importeAplicarVistaPrevia = 0;
                SeleccionarIndiceInicial(cmbTipoAlumno);
                SeleccionarIndiceInicial(cmbCurso);
                SeleccionarIndiceInicial(cmbEtapa);
                SeleccionarIndiceInicial(cmbNivel);
                SeleccionarIndiceInicial(cmbSalon);
                dtpInicioCurso.Value = dtpFecInscripcion.Value = dtActualizacion.Value = DateTime.Today;
                AplicarModo();

                // Restablecer Text después de los combos y del cambio de modo.
                // Mantener las banderas activas evita recalcular los importes.
                txtAlumnoId.Text = "";
                txtNombreAlumno.Text = "";
                txtNoInscripcion.Text = "";
                txtClientId.Text = "";
                txtTeacherName.Text = "";
                txtHorarioCurso.Text = "";
                txtFacturaSTGPlus.Text = "";
                txtMontoOriginal.Text = "";
                txtMontoUtilizado.Text = "";
                txtMontoDisponible.Text = "";
                txtCostoCurso.Text = "";
                txtPagoCurso.Text = "";
                txtBalanceCurso.Text = "";
                lblNoInscripcion.Text = "";
                lblEstadoInscripcion.Text = "";
                lblEstadoInscripcion.BackColor = Color.Transparent;
                lblEstadoCaptura.Text = "";
                lblCicloEscolar.Text = "";
            }
            finally
            {
                _seleccionandoAlumno = false;
                _cargandoInscripcion = false;
            }
            txtAlumnoId.Focus();
        }

        private void MostrarAvisoPerfecta(bool mostrar)
        {
            if (lblAvisoPerfecta != null)
                lblAvisoPerfecta.Visible = mostrar;
        }

        private DataRow ConsultarAlumno(int id)
        {
            DataSet ds = DbDataOperations.ExecuteProcedure(
                CISOFTDataOperations.Database.Connection.NewCiSoft(),
                "dbo.NewCiSoft_GetInscriptionByStudent",
                new SqlParameter("@StudentId", SqlDbType.Int) { Value = id });
            return ds != null && ds.Tables.Count > 0 && ds.Tables[0].Rows.Count > 0
                ? ds.Tables[0].Rows[0] : null;
        }

        private bool ValidarAlumno(int id)
        {
            try
            {
                DataRow fila = ConsultarAlumno(id);
                if (fila == null)
                {
                    _studentIdSeleccionado = null;
                    _clientIdAlumno = null;
                    txtClientId.Clear();
                    AplicarModo();
                    MessageBox.Show("No se encontró un alumno con ese ID.");
                    return false;
                }
                _seleccionandoAlumno = true;
                try
                {
                    _studentIdSeleccionado = Convert.ToInt32(fila["StudentId"]);
                    _clientIdAlumno = fila.IsNull("ClientId") ? (int?)null : Convert.ToInt32(fila["ClientId"]);
                    txtAlumnoId.Text = _studentIdSeleccionado.Value.ToString();
                    txtNombreAlumno.Text = Convert.ToString(fila["StudentName"]);
                    txtClientId.Text = _clientIdAlumno.HasValue ? _clientIdAlumno.Value.ToString() : "";
                }
                finally { _seleccionandoAlumno = false; }
                CerrarVentanaBuscador();
                AplicarModo();
                if (ModoInscripcion == 1) cmbTipoAlumno.Focus();
                else btnBuscarInscripcion.Focus();
                return true;
            }
            catch (Exception ex)
            {
                _studentIdSeleccionado = null;
                _clientIdAlumno = null;
                txtClientId.Clear();
                AplicarModo();
                MessageBox.Show("No se pudo consultar al alumno: " + ex.Message);
                return false;
            }
        }

        private void txtAlumnoId_TextChanged(object sender, EventArgs e)
        {
            if (_seleccionandoAlumno || _cargandoInscripcion) return;
            _studentIdSeleccionado = null;
            _clientIdAlumno = null;
            MostrarAvisoPerfecta(false);
            _seleccionandoAlumno = true;
            try { txtNombreAlumno.Clear(); txtClientId.Clear(); }
            finally { _seleccionandoAlumno = false; }
            AplicarModo();
        }

        private void txtNombreAlumno_TextChanged(object sender, EventArgs e)
        {
            if (_seleccionandoAlumno || _cargandoInscripcion) return;
            _studentIdSeleccionado = null;
            _clientIdAlumno = null;
            MostrarAvisoPerfecta(false);
            _seleccionandoAlumno = true;
            try { txtAlumnoId.Clear(); txtClientId.Clear(); }
            finally { _seleccionandoAlumno = false; }
            AplicarModo();
            _timerBuscador.Stop();
            if (txtNombreAlumno.Text.Trim().Length >= 2) _timerBuscador.Start();
            else CerrarVentanaBuscador();
        }

        private void TimerBuscador_Tick(object sender, EventArgs e)
        {
            _timerBuscador.Stop();
            if (txtNombreAlumno.Enabled && txtNombreAlumno.Text.Trim().Length >= 2)
                MostrarVentanaBuscador(txtNombreAlumno.Text.Trim());
        }

        private void txtAlumnoId_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar != (char)Keys.Enter) return;
            e.Handled = true;
            if (int.TryParse(txtAlumnoId.Text.Trim(), out int id) && id > 0) ValidarAlumno(id);
            else MessageBox.Show("Ingresa un ID de alumno válido.");
        }

        private void txtNombreAlumno_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar != (char)Keys.Enter) return;
            e.Handled = true;
            _timerBuscador.Stop();
            string nombre = txtNombreAlumno.Text.Trim();
            if (nombre.Length >= 2) MostrarVentanaBuscador(nombre);
        }

        private void ControlBuscador_AlumnoSeleccionado(object sender, AlumnoSeleccionadoEventArgs e)
        {
            ValidarAlumno(e.StudentId);
        }

        private void ControlBuscador_SolicitudCerrar(object sender, EventArgs e) => CerrarVentanaBuscador();

        private void CerrarVentanaBuscador()
        {
            if (_ventanaBuscador != null && !_ventanaBuscador.IsDisposed) _ventanaBuscador.Close();
        }

        private void btnBuscarInscripcion_Click(object sender, EventArgs e)
        {
            if (!_studentIdSeleccionado.HasValue) return;
            try
            {
                DataRow fila = ConsultarAlumno(_studentIdSeleccionado.Value);
                if (fila == null) { RestablecerPantalla(); MessageBox.Show("Alumno no encontrado."); return; }
                _cargandoInscripcion = _seleccionandoAlumno = true;
                try
                {
                    _clientIdAlumno = fila.IsNull("ClientId") ? (int?)null : Convert.ToInt32(fila["ClientId"]);
                    txtClientId.Text = _clientIdAlumno.HasValue ? _clientIdAlumno.Value.ToString() : "";
                    _enrollmentRowId = fila.IsNull("EnrollmentRowId")
                        ? (long?)null : Convert.ToInt64(fila["EnrollmentRowId"]);
                    if (!_enrollmentRowId.HasValue)
                    {
                        ModoInscripcion = 1;
                        MostrarAvisoPerfecta(false);
                        lblEstadoCaptura.Text = "Nueva inscripción";
                    }
                    else
                    {
                        _inscripcionIdSeleccionada = fila.IsNull("InscriptionId")
                            ? (int?)null : Convert.ToInt32(fila["InscriptionId"]);
                        txtNoInscripcion.Text = _inscripcionIdSeleccionada.HasValue
                            ? _inscripcionIdSeleccionada.Value.ToString() : "";
                        lblNoInscripcion.Text = _inscripcionIdSeleccionada.HasValue
                            ? _inscripcionIdSeleccionada.Value.ToString() : "Pendiente de numerar";
                        SeleccionarValorCombo(cmbTipoAlumno, fila["StudentTypeId"]);
                        SeleccionarValorCombo(cmbCurso, fila["GroupId"]);
                        SeleccionarValorCombo(cmbEtapa, fila["PeriodId"]);
                        SeleccionarValorCombo(cmbNivel, fila["LevelId"]);
                        MostrarSalonAsignado(fila["ClassroomId"]);
                        txtTeacherName.Text = ValorComoTexto(fila["TeacherName"]);
                        txtHorarioCurso.Text = ObtenerHora(fila, "StarTime") + " - " + ObtenerHora(fila, "EndTime");
                        AsignarFecha(dtpInicioCurso, fila["StartDate"]);
                        AsignarFecha(dtpFecInscripcion, fila["InscriptionDate"]);
                        AsignarFecha(dtActualizacion, fila["LastUpdate"]);
                        _totalInscripcion = LeerDecimal(fila["Total"]) ?? 0;
                        _totalOriginal = _totalInscripcion;
                        _tipoOriginal = fila.IsNull("StudentTypeId") ? (int?)null : Convert.ToInt32(fila["StudentTypeId"]);
                        // Automática (sin número) con "Descuento especial": tuvo calificación perfecta.
                        // El tipo se puede cambiar; el aviso se quita cuando la inscripción ya tiene número.
                        MostrarAvisoPerfecta(!_inscripcionIdSeleccionada.HasValue && _tipoOriginal == TipoDescuentoEspecial);
                        _saldoBase = LeerDecimal(fila["Balance"]) ?? 0;
                        _pagadoAnterior = _totalInscripcion - _saldoBase;
                        if (!_inscripcionIdSeleccionada.HasValue && _totalInscripcion == 0 &&
                            _saldoBase == 0 && cmbTipoAlumno.SelectedItem is DataRowView tipoFila)
                        {
                            _totalInscripcion = Convert.ToDecimal(tipoFila["Pricing"]);
                            _totalOriginal = _totalInscripcion;
                            _saldoBase = _totalInscripcion;
                        }
                        txtCostoCurso.Text = _totalInscripcion.ToString("C2");
                        txtBalanceCurso.Text = _saldoBase.ToString("C2");
                        txtPagoCurso.Text = 0m.ToString("C2");
                        txtFacturaSTGPlus.Text = ValorComoTexto(fila["DocumentNumber"]);
                        _documentoHistorico = txtFacturaSTGPlus.Text.Trim();
                        txtMontoOriginal.Text = FormatearMoneda(fila["SaldoOriginalFactura"]);
                        txtMontoUtilizado.Text = FormatearMoneda(fila["SaldoFacturaUtilizado"]);
                        txtMontoDisponible.Text = FormatearMoneda(fila["SaldoFacturaDisponible"]);
                        _documentoValidado = null;
                        _clientIdFactura = null;
                        MostrarEstadoInscripcion(fila["Status"]);
                        MostrarEstadoCaptura(fila["StatusCapture"]);
                        if (cmbEtapa.SelectedItem is DataRowView etapa)
                            lblCicloEscolar.Text = Convert.ToString(etapa["PeriodCode"]);
                        int? estado = fila.IsNull("Status") ? (int?)null : Convert.ToInt32(fila["Status"]);
                        // Pendiente de numerar: la automática de "Iniciar periodo" (Status 0) o una con Status 1
                        bool pendiente = !_inscripcionIdSeleccionada.HasValue && (estado ?? 0) <= 1;
                        ModoInscripcion = pendiente || (_inscripcionIdSeleccionada.HasValue && estado == 1) ? 2 : 3;
                        if (pendiente) lblEstadoCaptura.Text = "Pendiente de numerar";
                    }
                }
                finally { _cargandoInscripcion = _seleccionandoAlumno = false; }
                AplicarModo();
            }
            catch (Exception ex) { MessageBox.Show("No se pudo consultar la inscripción: " + ex.Message); }
        }

        private void TipoAlumnoCambiado()
        {
            if (_cargandoInscripcion || _cargandoTiposAlumno || _cargandoGrupos || ModoInscripcion == 0) return;
            if (cmbTipoAlumno.SelectedItem is DataRowView fila &&
                Convert.ToInt32(fila["StudentTypeId"]) > 0)
            {
                int tipo = Convert.ToInt32(fila["StudentTypeId"]);
                _totalInscripcion = _tipoOriginal == tipo ? _totalOriginal : Convert.ToDecimal(fila["Pricing"]);
                _saldoBase = _totalInscripcion - _pagadoAnterior;
                txtCostoCurso.Text = _totalInscripcion.ToString("C2");
            }
            else
            {
                _totalInscripcion = _saldoBase = 0;
                txtCostoCurso.Clear();
            }
            ActualizarVistaPreviaPago();
        }

        private void Factura_TextChanged(object sender, EventArgs e)
        {
            if (_cargandoInscripcion) return;
            _documentoValidado = null;
            _clientIdFactura = null;
            _saldoDisponibleFactura = 0;
            txtMontoOriginal.Clear();
            txtMontoUtilizado.Clear();
            txtMontoDisponible.Clear();
            txtClientId.Text = _clientIdAlumno.HasValue ? _clientIdAlumno.Value.ToString() : "";
            _actualizandoPago = true;
            try { txtPagoCurso.Text = 0m.ToString("N2"); }
            finally { _actualizandoPago = false; }
            ActualizarVistaPreviaPago();
        }

        private void txtFacturaSTGPlus_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar != (char)Keys.Enter) return;
            e.Handled = true;
            BuscarDocumentoTotal();
        }

        private void BuscarDocumentoTotal()
        {
            string documento = txtFacturaSTGPlus.Text.Trim();
            Factura_TextChanged(this, EventArgs.Empty);
            if (documento.Length == 0) return;
            try
            {
                DataSet ds = DbDataOperations.ExecuteProcedure(
                    CISOFTDataOperations.Database.Connection.NewCiSoft(),
                    "dbo.NewCiSoft_TotalPaymentByDocumentNumber",
                    new SqlParameter("@DocumentNumber", SqlDbType.VarChar, 50) { Value = documento },
                    new SqlParameter("@WarehouseID", SqlDbType.Int) { Value = 20 });
                if (ds == null || ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0)
                { MessageBox.Show("No se encontró una factura válida."); return; }
                DataRow fila = ds.Tables[0].Rows[0];
                if (fila.IsNull("TotalFactura") || fila.IsNull("ClientId") ||
                    Convert.ToDecimal(fila["TotalFactura"]) <= 0 || Convert.ToInt32(fila["ClientId"]) <= 0)
                { MessageBox.Show("No se encontró una factura válida con cliente."); return; }
                int cliente = Convert.ToInt32(fila["ClientId"]);
                if (_clientIdAlumno.HasValue && _clientIdAlumno.Value != cliente)
                {
                    MessageBox.Show("La factura no corresponde al cliente asignado. Favor de comunicarse a T.I.");
                    return;
                }
                decimal disponible = LeerDecimal(fila["SaldoDisponible"]) ?? 0;
                if (disponible < 0) { MessageBox.Show("La factura tiene un saldo inconsistente."); return; }
                _documentoValidado = documento;
                _clientIdFactura = cliente;
                _saldoDisponibleFactura = disponible;
                txtClientId.Text = (_clientIdAlumno ?? cliente).ToString();
                txtMontoOriginal.Text = FormatearMoneda(fila["TotalFactura"]);
                txtMontoUtilizado.Text = FormatearMoneda(fila["TotalAplicado"]);
                txtMontoDisponible.Text = disponible.ToString("C2");
                _actualizandoPago = true;
                try { txtPagoCurso.Text = Math.Max(0, Math.Min(_saldoBase, disponible)).ToString("N2"); }
                finally { _actualizandoPago = false; }
                ActualizarVistaPreviaPago();
            }
            catch (Exception ex) { MessageBox.Show("No se pudo consultar la factura: " + ex.Message); }
        }

        private void Pago_TextChanged(object sender, EventArgs e)
        {
            if (!_cargandoInscripcion && !_actualizandoPago) ActualizarVistaPreviaPago();
        }

        private bool LeerImporte(out decimal importe)
        {
            string texto = txtPagoCurso.Text.Trim();
            if (texto.Length == 0) { importe = 0; return true; }
            return decimal.TryParse(texto, NumberStyles.Currency, CultureInfo.CurrentCulture, out importe)
                && importe >= 0 && decimal.Round(importe, 2) == importe;
        }

        private void ActualizarVistaPreviaPago()
        {
            if (_cargandoInscripcion || ModoInscripcion == 0) return;
            decimal importe;
            if (!LeerImporte(out importe)) importe = 0;
            _importeAplicarVistaPrevia = importe;
            txtBalanceCurso.Text = (_saldoBase - importe).ToString("C2");
        }

        private void btnGuardar_Click(object sender, EventArgs e)
        {
            if (ModoInscripcion != 1 && ModoInscripcion != 2) return;
            if (!_studentIdSeleccionado.HasValue || _session == null || _session.UserId <= 0)
            { MessageBox.Show("Verifica el alumno y el usuario de la sesión."); return; }
            int tipo, grupo;
            if (!int.TryParse(Convert.ToString(cmbTipoAlumno.SelectedValue), out tipo) || tipo <= 0 ||
                !int.TryParse(Convert.ToString(cmbCurso.SelectedValue), out grupo) || grupo <= 0)
            { MessageBox.Show("Selecciona el tipo de alumno y el grupo."); return; }
            decimal importe;
            if (!LeerImporte(out importe) || importe > _saldoBase)
            { MessageBox.Show("El importe debe ser válido y no superar el saldo de la inscripción."); return; }
            string texto = txtFacturaSTGPlus.Text.Trim();
            bool validada = _documentoValidado != null &&
                string.Equals(texto, _documentoValidado, StringComparison.OrdinalIgnoreCase);
            if ((importe > 0 && !validada) ||
                (texto.Length > 0 && !validada && !string.Equals(texto, _documentoHistorico, StringComparison.OrdinalIgnoreCase)))
            { MessageBox.Show("Presiona Enter en la factura para validarla antes de guardar."); return; }
            if (importe > 0 && importe > _saldoDisponibleFactura)
            { MessageBox.Show("El importe supera el saldo disponible de la factura."); return; }
            try
            {
                var monto = new SqlParameter("@AmountApplied", SqlDbType.Decimal)
                    { Precision = 18, Scale = 2, Value = importe };
                DataSet ds = DbDataOperations.ExecuteProcedure(
                    CISOFTDataOperations.Database.Connection.NewCiSoft(),
                    "dbo.NewCiSoft_SaveEnrollment",
                    new SqlParameter("@StudentId", SqlDbType.Int) { Value = _studentIdSeleccionado.Value },
                    new SqlParameter("@StudentTypeId", SqlDbType.Int) { Value = tipo },
                    new SqlParameter("@GroupId", SqlDbType.Int) { Value = grupo },
                    new SqlParameter("@UserId", SqlDbType.Int) { Value = _session.UserId },
                    new SqlParameter("@InscriptionId", SqlDbType.Int)
                        { Value = (object)_inscripcionIdSeleccionada ?? DBNull.Value },
                    new SqlParameter("@EnrollmentRowId", SqlDbType.BigInt)
                        { Value = (object)_enrollmentRowId ?? DBNull.Value },
                    new SqlParameter("@DocumentNumber", SqlDbType.VarChar, 50)
                        { Value = validada ? (object)_documentoValidado : DBNull.Value },
                    monto, new SqlParameter("@WarehouseID", SqlDbType.Int) { Value = 20 });
                if (ds == null || ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0)
                { MessageBox.Show("No se recibió confirmación. Consulta la inscripción antes de reintentar."); return; }
                MessageBox.Show("Inscripción guardada correctamente.", "Inscripciones");
                RestablecerPantalla();
                txtAlumnoId.Focus();
            }
            catch (Exception ex) { MessageBox.Show("No se pudo guardar la inscripción: " + ex.Message); }
        }

        private void btnAccionEliminar_Click(object sender, EventArgs e)
        {
            if (ModoInscripcion != 2 || !_inscripcionIdSeleccionada.HasValue) return;
            if (_session == null || _session.UserId <= 0)
            { MessageBox.Show("No se pudo identificar al usuario."); return; }
            if (MessageBox.Show("¿Cancelar esta inscripción? Los pagos se conservarán.", "Inscripciones",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            try
            {
                DbDataOperations.ExecuteProcedure(
                    CISOFTDataOperations.Database.Connection.NewCiSoft(),
                    "dbo.NewCiSoft_CancelEnrollment",
                    new SqlParameter("@InscriptionId", SqlDbType.Int) { Value = _inscripcionIdSeleccionada.Value },
                    new SqlParameter("@EnrollmentRowId", SqlDbType.BigInt) { Value = _enrollmentRowId.Value },
                    new SqlParameter("@UserId", SqlDbType.Int) { Value = _session.UserId });
                MessageBox.Show("Inscripción cancelada.");
                RestablecerPantalla();
            }
            catch (Exception ex) { MessageBox.Show("No se pudo cancelar: " + ex.Message); }
        }

        private void btnNuevaInscripcion_Click(object sender, EventArgs e)
        {
            RestablecerPantalla();
            ModoInscripcion = 1;
            lblEstadoCaptura.Text = "Registro en proceso";
            AplicarModo();
            txtAlumnoId.Focus();
        }

        private void btnCancelar_Click(object sender, EventArgs e) => RestablecerPantalla();
        private void btnSalir_Click(object sender, EventArgs e) => BackRequested?.Invoke(this, EventArgs.Empty);
    }
}
