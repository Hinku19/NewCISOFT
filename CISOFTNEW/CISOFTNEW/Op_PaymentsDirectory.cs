using CISOFTDataOperations.Database;
using CISOFTDataOperations.Security;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace CISOFTNEW
{
    /// <summary>
    /// Pantalla para buscar alumnos, seleccionar una inscripción,
    /// registrar pagos y consultar/cancelar sus aplicaciones.
    /// </summary>
    public partial class Op_PaymentsDirectory : UserControl
    {
        private UserSession _session;
        private bool _cargandoInscripciones;
        private string _documentoFacturaConsultado;

        public event EventHandler BackRequested;

        // El diseñador de WinForms necesita un constructor sin parámetros.
        public Op_PaymentsDirectory()
        {
            InitializeComponent();
            InicializarPantalla();
        }

        public Op_PaymentsDirectory(UserSession sesion) : this()
        {
            _session = sesion;
        }

        #region Inicialización

        private void InicializarPantalla()
        {
            // El panel Guna ya tiene BorderRadius configurado en el Designer.
            pnlHistoryGrid.FillColor = Color.White;
            pnlHistoryGrid.Padding = Padding.Empty;

            dgvHistorialPagos.Dock = DockStyle.Fill;
            dgvHistorialPagos.BorderStyle = BorderStyle.None;
            dgvHistorialPagos.BackgroundColor = Color.White;

            ConfigurarDgvHistorialPagos();

            // El Designer ya conecta los demás eventos. Estos dos no están
            // conectados en el Designer recibido.
            //btnConsultarFactura.Click += btnConsultarFactura_Click;
            txtAmount.TextChanged += txtAmount_TextChanged;

            ReiniciarResumen();
        }

        #endregion

        #region Propiedades de datos de la pantalla

        public int? StudentId
        {
            get
            {
                int id;
                return int.TryParse(txtStudentId.Text.Trim(), out id) && id > 0
                    ? (int?)id
                    : null;
            }
        }

        public int? InscriptionId
        {
            get
            {
                int id;
                return int.TryParse(Convert.ToString(cmbInscription.SelectedValue), out id)
                    && id > 0
                    ? (int?)id
                    : null;
            }
        }

        public int? ClientId
        {
            get
            {
                int id;
                return int.TryParse(txtClientId.Text.Trim(), out id) && id > 0
                    ? (int?)id
                    : null;
            }
        }

        public decimal? TotalFactura { get { return LeerImporte(txtInvoiceTotal.Text); } }
        public decimal? SaldoFacturaDisponible { get { return LeerImporte(txtInvoiceAvailable.Text); } }
        public decimal? ImportePago { get { return LeerImporte(txtAmount.Text); } }
        public decimal? SaldoInscripcion { get; private set; }
        public string DocumentNumber { get { return txtDocumentNumber.Text.Trim(); } }
       // public string FormaPago { get { return cmbPayMethod.Text.Trim(); } }
        public string DescripcionPago { get { return txtDescription.Text.Trim(); } }
        public DateTime FechaPago { get { return dtpPayDate.Value.Date; } }

        #endregion

        #region Búsqueda de alumno e inscripciones

        private void txtStudentId_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar == (char)Keys.Enter)
            {
                e.Handled = true;

                if (!StudentId.HasValue)
                {
                    MostrarValidacion("Ingresa un ID de alumno válido.");
                    txtStudentId.Focus();
                    return;
                }

                BuscarAlumnoPorId(StudentId.Value);
                return;
            }

            // Permitir números y teclas de control como Backspace.
            e.Handled = !char.IsDigit(e.KeyChar) &&
                        !char.IsControl(e.KeyChar);
        }

        // Estos dos eventos están conectados desde el Designer actual.
        // Se conservan para que el archivo de diseño compile; no requieren acción.
        private void txtStudentName_TextChanged(object sender, EventArgs e)
        {
        }

        private void lblSumStudentTitle_Click(object sender, EventArgs e)
        {
        }

        private void BuscarAlumnoPorId(int studentId)
        {
            try
            {
                DataSet ds = CISOFTDataOperations.Database.DataOperations.ExecuteProcedure(
                    Connection.NewCiSoft(),
                    "dbo.NewCiSoft_SearchStudent",
                    new SqlParameter("@StudentId", SqlDbType.Int) { Value = studentId },
                    new SqlParameter("@StudentName", SqlDbType.VarChar, 100)
                    {
                        Value = DBNull.Value
                    });

                if (!TieneFilas(ds))
                {
                    LimpiarAlumnoEInscripciones();
                    MessageBox.Show("No se encontró un alumno con ese ID.", "Búsqueda",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                DataRow alumno = ds.Tables[0].Rows[0];
                int idEncontrado = Convert.ToInt32(alumno["StudentId"]);
                string nombre = Convert.ToString(alumno["StudentName"]);

                CargarAlumno(idEncontrado, nombre);
                CargarInscripciones(idEncontrado);
                CargarHistorialPagos(idEncontrado);
            }
            catch (Exception ex)
            {
                LimpiarAlumnoEInscripciones();
                MostrarError("No se pudo buscar al alumno: " + ex.Message);
            }
        }

        private void CargarInscripciones(int studentId)
        {
            DataTable opciones = new DataTable();
            opciones.Columns.Add("InscriptionId", typeof(int));
            opciones.Columns.Add("InscriptionDisplay", typeof(string));
            opciones.Rows.Add(-1, "--Seleccione una inscripción--");

            _cargandoInscripciones = true;
            try
            {
                DataSet ds = CISOFTDataOperations.Database.DataOperations.ExecuteProcedure(
                    Connection.NewCiSoft(),
                    "dbo.NewCiSoft_GetAllInscriptionByStudent",
                    new SqlParameter("@StudentId", SqlDbType.Int) { Value = studentId });

                if (TieneFilas(ds))
                {
                    DataTable resultado = ds.Tables[0];
                    foreach (DataRow fila in resultado.Rows)
                    {
                        if (!resultado.Columns.Contains("InscriptionId") ||
                            fila["InscriptionId"] == DBNull.Value)
                            continue;

                        int id = Convert.ToInt32(fila["InscriptionId"]);
                        string fecha = "Fecha no disponible";

                        if (resultado.Columns.Contains("InscriptionDate") &&
                            fila["InscriptionDate"] != DBNull.Value)
                        {
                            fecha = Convert.ToDateTime(fila["InscriptionDate"])
                                .ToString("yyyy-MM-dd");
                        }

                        opciones.Rows.Add(id, id + " | " + fecha);
                    }
                }
            }
            catch (Exception ex)
            {
                MostrarError("No se pudieron cargar las inscripciones: " + ex.Message);
            }
            finally
            {
                cmbInscription.DataSource = null;
                cmbInscription.DisplayMember = "InscriptionDisplay";
                cmbInscription.ValueMember = "InscriptionId";
                cmbInscription.DataSource = opciones;
                cmbInscription.SelectedIndex = 0;
                _cargandoInscripciones = false;
                LimpiarDatosInscripcionSeleccionada();
            }
        }

        private void cmbInscription_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_cargandoInscripciones || !InscriptionId.HasValue)
            {
                LimpiarDatosInscripcionSeleccionada();
                return;
            }

            CargarDatosInscripcion(InscriptionId.Value);
        }

        private void CargarDatosInscripcion(int inscriptionId)
        {
            try
            {
                DataSet ds = CISOFTDataOperations.Database.DataOperations.ExecuteProcedure(
                    Connection.NewCiSoft(),
                    "dbo.NewCiSoft_GetInscriptionByStudent_ForPay",
                    new SqlParameter("@InscriptionId", SqlDbType.Int)
                    {
                        Value = inscriptionId
                    });

                if (!TieneFilas(ds))
                {
                    LimpiarDatosInscripcionSeleccionada();
                    MessageBox.Show("No se encontró la inscripción seleccionada.", "Consulta",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                DataRow fila = ds.Tables[0].Rows[0];
                int studentId = Convert.ToInt32(fila["StudentId"]);
                string nombre = Convert.ToString(fila["StudentName"]);
                CargarAlumno(studentId, nombre);

                string grupo = LeerTexto(fila, "GroupName");
                string numeroGrupo = LeerTexto(fila, "GroupNumber");
                string periodo = LeerTexto(fila, "PeriodCode");
                string grupoCiclo = ConstruirGrupoCiclo(fila);

                EstablecerResumenInscripcion(
                    inscriptionId,
                    grupoCiclo,
                    ObtenerDecimal(fila, "Balance"));

                // Al cambiar de inscripción se deja limpia la captura para
                // evitar reutilizar una factura o un importe anterior.
                LimpiarCapturaPago();
            }
            catch (Exception ex)
            {
                MostrarError("No se pudieron cargar los datos de la inscripción: " + ex.Message);
            }
        }

        private static string ConstruirGrupoCiclo(DataRow fila)
        {
            string nivel = LeerTexto(fila, "LevelCode");
            string numeroGrupo = LeerTexto(fila, "GroupNumber");
            string periodo = LeerTexto(fila, "PeriodCode");

            if (string.IsNullOrWhiteSpace(nivel) ||
                string.IsNullOrWhiteSpace(numeroGrupo))
                return "—";

            return string.IsNullOrWhiteSpace(periodo)
                ? $"{nivel} - {numeroGrupo}"
                : $"{nivel} - {numeroGrupo} | {periodo}";
        }

        #endregion

        #region Consulta y captura de factura

        //private void btnConsultarFactura_Click(object sender, EventArgs e)
        //{
        //    ConsultarFactura();
        //}

        private void txtDocumentNumber_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar == (char)Keys.Enter)
            {
                e.Handled = true;
                //btnConsultarFactura.PerformClick();
                ConsultarFactura();
            }
        }

        private void ConsultarFactura()
        {
            if (string.IsNullOrWhiteSpace(DocumentNumber))
            {
                MostrarValidacion("Escribe el número de factura.");
                txtDocumentNumber.Focus();
                return;
            }

            try
            {
                DataSet ds = CISOFTDataOperations.Database.DataOperations.ExecuteProcedure(
                    Connection.NewCiSoft(),
                    "dbo.NewCiSoft_TotalPaymentByDocumentNumber",
                    new SqlParameter("@DocumentNumber", SqlDbType.VarChar, 50)
                    {
                        Value = DocumentNumber
                    });

                if (!TieneFilas(ds) || ds.Tables[0].Rows[0]["TotalFactura"] == DBNull.Value)
                {
                    LimpiarFactura();
                    MostrarValidacion("No se encontró una factura válida.");
                    return;
                }

                DataRow fila = ds.Tables[0].Rows[0];
                CargarFactura(
                    DocumentNumber,
                    ObtenerEntero(fila, "ClientId"),
                    ObtenerDecimal(fila, "TotalFactura"),
                    ObtenerDecimal(fila, "TotalAplicado"),
                    ObtenerDecimal(fila, "SaldoDisponible"));

                ActualizarVistaPreviaSaldo();
            }
            catch (Exception ex)
            {
                LimpiarFactura();
                MostrarError("No se pudo consultar la factura: " + ex.Message);
            }
        }

        public void CargarFactura(
            string documentNumber,
            int? clientId,
            decimal? totalFactura,
            decimal? totalUtilizado,
            decimal? saldoDisponible)
        {
            _documentoFacturaConsultado = documentNumber ?? string.Empty;
            txtDocumentNumber.Text = _documentoFacturaConsultado;
            txtClientId.Text = clientId.HasValue ? clientId.Value.ToString() : string.Empty;
            txtInvoiceTotal.Text = FormatearMoneda(totalFactura);
            txtInvoiceUsed.Text = FormatearMoneda(totalUtilizado);
            txtInvoiceAvailable.Text = FormatearMoneda(saldoDisponible);
        }

        private void LimpiarFactura()
        {
            _documentoFacturaConsultado = null;
            txtClientId.Clear();
            txtInvoiceTotal.Clear();
            txtInvoiceUsed.Clear();
            txtInvoiceAvailable.Clear();
        }

        #endregion

        #region Registro del pago

        private void btnGuardarPago_Click(object sender, EventArgs e)
        {
            if (_session == null || _session.UserId <= 0)
            {
                MostrarValidacion("No se pudo identificar al usuario de la sesión.");
                return;
            }

            if (!StudentId.HasValue || !InscriptionId.HasValue)
            {
                MostrarValidacion("Busca al alumno y selecciona una inscripción.");
                return;
            }

            if (string.IsNullOrWhiteSpace(DocumentNumber) ||
                !string.Equals(DocumentNumber, _documentoFacturaConsultado,
                    StringComparison.OrdinalIgnoreCase) ||
                !ClientId.HasValue || !TotalFactura.HasValue ||
                !SaldoFacturaDisponible.HasValue)
            {
                MostrarValidacion("Consulta la factura antes de guardar el pago.");
                txtDocumentNumber.Focus();
                return;
            }

            if (!ImportePago.HasValue || ImportePago.Value <= 0m)
            {
                MostrarValidacion("El importe debe ser mayor que cero.");
                txtAmount.Focus();
                return;
            }

            if (ImportePago.Value > SaldoFacturaDisponible.Value)
            {
                MostrarValidacion("El importe supera el saldo disponible de la factura.");
                txtAmount.Focus();
                return;
            }

            if (SaldoInscripcion.HasValue && ImportePago.Value > SaldoInscripcion.Value)
            {
                MostrarValidacion("El importe supera el saldo pendiente de la inscripción.");
                txtAmount.Focus();
                return;
            }

            //if (cmbPayMethod.SelectedIndex <= 0 || string.IsNullOrWhiteSpace(FormaPago))
            //{
            //    MostrarValidacion("Selecciona la forma de pago.");
            //    cmbPayMethod.Focus();
            //    return;
            //}

            try
            {
                DataSet ds = CISOFTDataOperations.Database.DataOperations.ExecuteProcedure(
                    Connection.NewCiSoft(),
                    "dbo.NewCiSoft_RegisterPayment",
                    new SqlParameter("@InscriptionId", SqlDbType.Int)
                    {
                        Value = InscriptionId.Value
                    },
                    new SqlParameter("@DocumentNumber", SqlDbType.VarChar, 50)
                    {
                        Value = DocumentNumber
                    },
                    new SqlParameter("@ClientId", SqlDbType.Int)
                    {
                        Value = ClientId.Value
                    },
                    ParametroDecimal("@InvoiceTotal", TotalFactura.Value),
                    ParametroDecimal("@AmountApplied", ImportePago.Value),
                    new SqlParameter("@PayDate", SqlDbType.DateTime)
                    {
                        Value = FechaPago
                    },
                    //new SqlParameter("@PaymentMethod", SqlDbType.VarChar, 30)
                    //{
                    //    Value = FormaPago
                    //},
                    new SqlParameter("@UserId", SqlDbType.Int)
                    {
                        Value = _session.UserId
                    },
                    new SqlParameter("@Description", SqlDbType.VarChar, 100)
                    {
                        Value = string.IsNullOrWhiteSpace(DescripcionPago)
                            ? (object)DBNull.Value
                            : DescripcionPago
                    });

                if (!TieneFilas(ds))
                {
                    MostrarValidacion("El procedimiento no confirmó el registro del pago.");
                    return;
                }

                DataRow resultado = ds.Tables[0].Rows[0];
                decimal? nuevoSaldo = ObtenerDecimal(resultado, "SaldoPendiente");
                decimal? totalUsado = ObtenerDecimal(resultado, "TotalUtilizado");
                decimal? saldoFactura = ObtenerDecimal(resultado, "SaldoDisponibleFactura");
                decimal? totalFactura = ObtenerDecimal(resultado, "TotalFactura");

                CargarFactura(
                    DocumentNumber,
                    ClientId,
                    totalFactura,
                    totalUsado,
                    saldoFactura);

                EstablecerResumenInscripcion(
                    InscriptionId,
                    lblSumGroupValue.Text,
                    nuevoSaldo);

                txtAmount.Clear();
                txtDescription.Clear();

                CargarHistorialPagos(StudentId.Value);

                MessageBox.Show(
                    LeerTexto(resultado, "Mensaje", "Pago registrado correctamente."),
                    "Pagos",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MostrarError("No se pudo guardar el pago: " + ex.Message);
            }
        }

        private static SqlParameter ParametroDecimal(string nombre, decimal valor)
        {
            return new SqlParameter(nombre, SqlDbType.Decimal)
            {
                Precision = 18,
                Scale = 2,
                Value = valor
            };
        }

        private void btnLimpiar_Click(object sender, EventArgs e)
        {
            LimpiarCapturaPago();
        }

        private void LimpiarCapturaPago()
        {
            LimpiarFactura();
            txtDocumentNumber.Clear();
            txtAmount.Clear();
            txtDescription.Clear();
            dtpPayDate.Value = DateTime.Today;
            //if (cmbPayMethod.Items.Count > 0)
            //    cmbPayMethod.SelectedIndex = 0;
            ActualizarVistaPreviaSaldo();
        }

        #endregion

        #region Historial y detalle de pagos

        private void ConfigurarDgvHistorialPagos()
        {
            dgvHistorialPagos.AutoGenerateColumns = false;
            dgvHistorialPagos.AllowUserToAddRows = false;
            dgvHistorialPagos.AllowUserToDeleteRows = false;
            dgvHistorialPagos.ReadOnly = false;
            dgvHistorialPagos.MultiSelect = false;
            dgvHistorialPagos.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvHistorialPagos.RowHeadersVisible = false;
            dgvHistorialPagos.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvHistorialPagos.Columns.Clear();

            dgvHistorialPagos.Columns.Add(new DataGridViewCheckBoxColumn
            {
                Name = "colSeleccionar",
                HeaderText = string.Empty,
                Width = 32,
                MinimumWidth = 32,
                AutoSizeMode = DataGridViewAutoSizeColumnMode.None,
                ReadOnly = false
            });

            AgregarColumnaHistorial("colInscripcion", "Inscripción", "InscriptionId");
            AgregarColumnaHistorial("colFecha", "Fecha", "FechaUltimoPago", "dd/MM/yyyy");
            AgregarColumnaHistorial("colFactura", "Factura de pago", "FacturaPago");
            AgregarColumnaHistorial("colSaldoOriginal", "Saldo original", "SaldoOriginal", "C2");
            AgregarColumnaHistorial("colImportePagar", "Importe a pagar", "ImporteAPagar", "C2");
            AgregarColumnaHistorial("colImportePagado", "Importe pagado", "ImportePagado", "C2");
            AgregarColumnaHistorial("colSaldoPendiente", "Saldo pendiente", "SaldoPendiente", "C2");
            AgregarColumnaHistorial("colEstado", "Estado", "Estado");
            AgregarColumnaHistorial("colUsuario", "Usuario que aplicó", "Usuario");

            dgvHistorialPagos.ColumnHeadersDefaultCellStyle.Alignment =
                DataGridViewContentAlignment.MiddleCenter;
            dgvHistorialPagos.DefaultCellStyle.Alignment =
                DataGridViewContentAlignment.MiddleCenter;
            dgvHistorialPagos.Columns["colSeleccionar"].DefaultCellStyle.Alignment =
                DataGridViewContentAlignment.MiddleCenter;

            dgvHistorialPagos.Columns["colInscripcion"].FillWeight = 75;
            dgvHistorialPagos.Columns["colFecha"].FillWeight = 90;
            dgvHistorialPagos.Columns["colFactura"].FillWeight = 110;
            dgvHistorialPagos.Columns["colSaldoOriginal"].FillWeight = 100;
            dgvHistorialPagos.Columns["colImportePagar"].FillWeight = 100;
            dgvHistorialPagos.Columns["colImportePagado"].FillWeight = 100;
            dgvHistorialPagos.Columns["colSaldoPendiente"].FillWeight = 100;
            dgvHistorialPagos.Columns["colEstado"].FillWeight = 95;
            dgvHistorialPagos.Columns["colUsuario"].FillWeight = 180;
        }

        private void AgregarColumnaHistorial(
            string nombre, string encabezado, string campo, string formato = null)
        {
            var columna = new DataGridViewTextBoxColumn
            {
                Name = nombre,
                HeaderText = encabezado,
                DataPropertyName = campo,
                ReadOnly = true,
                SortMode = DataGridViewColumnSortMode.Automatic
            };

            if (!string.IsNullOrWhiteSpace(formato))
                columna.DefaultCellStyle.Format = formato;

            dgvHistorialPagos.Columns.Add(columna);
        }

        private void CargarHistorialPagos(int studentId)
        {
            try
            {
                DataSet ds = CISOFTDataOperations.Database.DataOperations.ExecuteProcedure(
                    Connection.NewCiSoft(),
                    "dbo.NewCiSoft_GetPaymentHistoryByStudent",
                    new SqlParameter("@StudentId", SqlDbType.Int) { Value = studentId });

                dgvHistorialPagos.DataSource = TieneTabla(ds) ? ds.Tables[0] : null;
            }
            catch (Exception ex)
            {
                MostrarError("No se pudo cargar el historial de pagos: " + ex.Message);
            }
        }

        private void dgvHistorialPagos_CellFormatting(
            object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 ||
                dgvHistorialPagos.Columns[e.ColumnIndex].Name != "colEstado" ||
                e.Value == null)
                return;

            e.CellStyle.Font = new Font(dgvHistorialPagos.Font, FontStyle.Bold);
            string estado = Convert.ToString(e.Value);

            if (estado.IndexOf("Pagado", StringComparison.OrdinalIgnoreCase) >= 0 &&
                estado.IndexOf("Pendiente", StringComparison.OrdinalIgnoreCase) < 0)
            {
                e.CellStyle.BackColor = Color.FromArgb(230, 245, 234);
                e.CellStyle.ForeColor = Color.FromArgb(35, 120, 65);
                e.CellStyle.SelectionBackColor = e.CellStyle.BackColor;
                e.CellStyle.SelectionForeColor = e.CellStyle.ForeColor;
            }
            else if (estado.IndexOf("Pendiente", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                e.CellStyle.BackColor = Color.FromArgb(255, 246, 214);
                e.CellStyle.ForeColor = Color.FromArgb(138, 100, 0);
                e.CellStyle.SelectionBackColor = e.CellStyle.BackColor;
                e.CellStyle.SelectionForeColor = e.CellStyle.ForeColor;
            }
        }

        private void btnDetalle_Click(object sender, EventArgs e)
        {
            dgvHistorialPagos.EndEdit();

            DataTable detalles = null;

            try
            {
                foreach (DataGridViewRow fila in dgvHistorialPagos.Rows)
                {
                    bool seleccionada =
                        fila.Cells["colSeleccionar"].Value != null &&
                        Convert.ToBoolean(fila.Cells["colSeleccionar"].Value);

                    if (!seleccionada ||
                        fila.Cells["colInscripcion"].Value == null)
                        continue;

                    int inscriptionId = Convert.ToInt32(
                        fila.Cells["colInscripcion"].Value);

                    DataSet ds = CISOFTDataOperations.Database.DataOperations
                        .ExecuteProcedure(
                            Connection.NewCiSoft(),
                            "dbo.NewCiSoft_GetPaymentDetailsByInscription",
                            new SqlParameter("@InscriptionId", SqlDbType.Int)
                            {
                                Value = inscriptionId
                            });

                    if (!TieneTabla(ds))
                        continue;

                    if (detalles == null)
                        detalles = ds.Tables[0].Clone();

                    foreach (DataRow detalle in ds.Tables[0].Rows)
                        detalles.ImportRow(detalle);
                }

                if (detalles == null || detalles.Rows.Count == 0)
                {
                    MostrarValidacion(
                        "Marca una o más inscripciones con pagos para ver el detalle.");

                    return;
                }

                // Crear y preparar el UserControl
                var controlDetalle = new T_DetallePagos
                {
                    Size = new Size(1000, 500)
                };

                controlDetalle.CargarDetalle(detalles);
                controlDetalle.CancelarPagos = CancelarPagosSeleccionados;

                // Abrir mediante FormHelper
                FormHelper.MostrarUserControl(
                    controlDetalle,
                    this.FindForm(),

                    resultado =>
                    {
                        if (resultado == DialogResult.OK &&
                            StudentId.HasValue)
                        {
                            CargarHistorialPagos(StudentId.Value);
                        }
                    },

                    "Detalle de pagos seleccionados",

                    ventana =>
                    {
                        ventana.KeyPreview = true;

                        ventana.KeyDown += (s, args) =>
                        {
                            if (args.KeyCode == Keys.Escape)
                            {
                                ventana.Close();
                                args.Handled = true;
                            }
                        };
                    }
                );
            }
            catch (Exception ex)
            {
                MostrarError(
                    "No se pudieron cargar los detalles: " + ex.Message);
            }
        }

        private bool CancelarPagosSeleccionados(List<int> ids)
        {
            if (_session == null || _session.UserId <= 0 || ids == null || ids.Count == 0)
                return false;

            try
            {
                string listaIds = string.Join(",", ids.Distinct().Select(id => id.ToString()));
                DataSet ds = CISOFTDataOperations.Database.DataOperations.ExecuteProcedure(
                    Connection.NewCiSoft(),
                    "dbo.NewCiSoft_CancelPaymentDetails",
                    new SqlParameter("@PayDetailsIds", SqlDbType.VarChar, -1)
                    {
                        Value = listaIds
                    },
                    new SqlParameter("@UserId", SqlDbType.Int)
                    {
                        Value = _session.UserId
                    },
                    new SqlParameter("@CancellationReason", SqlDbType.VarChar, 200)
                    {
                        Value = "Cancelación desde el historial de pagos"
                    });

                return TieneFilas(ds);
            }
            catch (Exception ex)
            {
                MostrarError("No se pudieron cancelar los pagos: " + ex.Message);
                return false;
            }
        }

        #endregion

        #region Métodos públicos para cargar datos

        public void CargarAlumno(int studentId, string studentName)
        {
            txtStudentId.Text = studentId.ToString();
            txtStudentName.Text = studentName ?? string.Empty;
            lblSumStudentValue.Text = studentId + " · " + txtStudentName.Text;
        }

        public void EstablecerResumenInscripcion(
            int? inscriptionId, string grupoYCiclo, decimal? saldoPendiente)
        {
            lblSumEnrollmentValue.Text = inscriptionId.HasValue
                ? inscriptionId.Value.ToString()
                : "—";
            lblSumGroupValue.Text = string.IsNullOrWhiteSpace(grupoYCiclo)
                ? "—"
                : grupoYCiclo;
            SaldoInscripcion = saldoPendiente;
            lblSumBalanceValue.Text = FormatearMoneda(saldoPendiente);
            ActualizarVistaPreviaSaldo();
        }

        #endregion

        #region Saldo, limpieza y utilidades

        private void txtAmount_TextChanged(object sender, EventArgs e)
        {
            ActualizarVistaPreviaSaldo();
        }

        private void ActualizarVistaPreviaSaldo()
        {
            decimal? importe = LeerImporte(txtAmount.Text);
            decimal saldo = SaldoInscripcion.GetValueOrDefault();

            if (SaldoInscripcion.HasValue && importe.HasValue)
                saldo = Math.Max(0m, SaldoInscripcion.Value - importe.Value);

            lblBalanceAfterPayment.Text =
                "Saldo después del pago: " + FormatearMoneda(saldo);
        }

        private void LimpiarDatosInscripcionSeleccionada()
        {
            EstablecerResumenInscripcion(null, null, null);
            LimpiarCapturaPago();
        }

        private void LimpiarAlumnoEInscripciones()
        {
            txtStudentName.Clear();
            cmbInscription.DataSource = null;
            dgvHistorialPagos.DataSource = null;
            LimpiarDatosInscripcionSeleccionada();
        }

        private void ReiniciarResumen()
        {
            lblSumStudentValue.Text = "Busca un alumno";
            LimpiarDatosInscripcionSeleccionada();
        }

        private static bool TieneTabla(DataSet ds)
        {
            return ds != null && ds.Tables.Count > 0;
        }

        private static bool TieneFilas(DataSet ds)
        {
            return TieneTabla(ds) && ds.Tables[0].Rows.Count > 0;
        }

        private static decimal? ObtenerDecimal(DataRow fila, string columna)
        {
            return fila.Table.Columns.Contains(columna) && fila[columna] != DBNull.Value
                ? (decimal?)Convert.ToDecimal(fila[columna])
                : null;
        }

        private static int? ObtenerEntero(DataRow fila, string columna)
        {
            return fila.Table.Columns.Contains(columna) && fila[columna] != DBNull.Value
                ? (int?)Convert.ToInt32(fila[columna])
                : null;
        }

        private static string LeerTexto(DataRow fila, string columna, string predeterminado = "")
        {
            return fila.Table.Columns.Contains(columna) && fila[columna] != DBNull.Value
                ? Convert.ToString(fila[columna])
                : predeterminado;
        }

        private static decimal? LeerImporte(string texto)
        {
            decimal valor;
            return decimal.TryParse(texto, NumberStyles.Currency,
                CultureInfo.CurrentCulture, out valor)
                ? (decimal?)valor
                : null;
        }

        private static string FormatearMoneda(decimal? valor)
        {
            return valor.HasValue
                ? valor.Value.ToString("C2", CultureInfo.CurrentCulture)
                : "$0.00";
        }

        private static void MostrarValidacion(string mensaje)
        {
            MessageBox.Show(mensaje, "Revisa los datos", MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }

        private static void MostrarError(string mensaje)
        {
            MessageBox.Show(mensaje, "Error", MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }

        private void btnExit_Click(object sender, EventArgs e)
        {
            BackRequested?.Invoke(this, EventArgs.Empty);
        }

        #endregion
    }
}
