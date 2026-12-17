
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
    /// <summary>
    /// Pantalla para consultar inscripciones, registrar pagos
    /// y solicitar la cancelación de una aplicación de pago.
    /// La conexión a los procedimientos almacenados se realiza desde el formulario contenedor.
    /// </summary>
    public partial class Op_PaymentsDirectory : UserControl
    {
        private int? _studentIdSeleccionado;
        private readonly System.Windows.Forms.Timer _timerBuscador = new System.Windows.Forms.Timer();
        private Form _ventanaBuscador;
        private T_Buscar _controlBuscador;
        private bool _seleccionandoAlumno;
        private bool _inicializado;
        private decimal _saldoDisponibleFactura;
        private decimal _totalInscripcion;
        private decimal _importeAplicarVistaPrevia;
        private UserSession _session;
        public event EventHandler BuscarAlumnoSolicitado;
        public event EventHandler ConsultarFacturaSolicitada;
        public event EventHandler GuardarPagoSolicitado;
        public event EventHandler CancelarPagoSolicitado;
        public event EventHandler SalirSolicitado;
        public event EventHandler BackRequested;

        public Op_PaymentsDirectory(UserSession sesion)
        {
            InitializeComponent();
            _session = sesion;

            btnBuscarAlumno.Click += btnBuscarAlumno_Click;
            btnGuardarPago.Click += btnGuardarPago_Click;
            btnCancelarPago.Click += btnCancelarPago_Click;
            txtDocumentNumber.KeyPress += txtDocumentNumber_KeyPress;
            txtAmount.TextChanged += txtAmount_TextChanged;
        }

        #region Valores para conectar con la capa de datos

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
                return int.TryParse(
                    Convert.ToString(cmbInscription.SelectedValue),
                    out id) && id > 0
                    ? (int?)id
                    : null;
            }
        }

        public decimal? SaldoInscripcion { get; private set; }

        public int? PayDetailsIdSeleccionado
        {
            get
            {
                if (dgvPayments.SelectedRows.Count == 0 ||
                    !dgvPayments.Columns.Contains("PayDetailsId"))
                    return null;

                object value = dgvPayments.SelectedRows[0]
                    .Cells["PayDetailsId"].Value;

                int id;
                return value != null &&
                       value != DBNull.Value &&
                       int.TryParse(Convert.ToString(value), out id) &&
                       id > 0
                    ? (int?)id
                    : null;
            }
        }

        public string NombreAlumno
        {
            get { return txtStudentName.Text.Trim(); }
        }

        public string DocumentNumber
        {
            get { return txtDocumentNumber.Text.Trim(); }
        }

        public int? ClientId
        {
            get
            {
                int id;
                return int.TryParse(txtClientId.Text.Trim(), out id)
                    ? (int?)id
                    : null;
            }
        }

        public decimal? TotalFactura
        {
            get { return LeerImporte(txtInvoiceTotal.Text); }
        }

        public decimal? SaldoFacturaDisponible
        {
            get { return LeerImporte(txtInvoiceAvailable.Text); }
        }

        public decimal? ImportePago
        {
            get { return LeerImporte(txtAmount.Text); }
        }

        public DateTime FechaPago
        {
            get { return dtpPayDate.Value.Date; }
        }

        public string FormaPago
        {
            get { return cmbPayMethod.Text.Trim(); }
        }

        public string DescripcionPago
        {
            get { return txtDescription.Text.Trim(); }
        }

        #endregion

        #region Métodos públicos para mostrar información

        public void CargarAlumno(int studentId, string studentName)
        {
            txtStudentId.Text = studentId.ToString();
            txtStudentName.Text = studentName ?? string.Empty;
            lblSumStudentValue.Text = studentId + " · " + txtStudentName.Text;
        }

        public void EstablecerResumenInscripcion(
            int? inscriptionId,
            string grupoYCiclo,
            decimal? saldoPendiente)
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

        /// <summary>
        /// Se espera una tabla con InscriptionId y una columna para mostrar,
        /// por ejemplo InscriptionDisplay.
        /// </summary>
        public void CargarInscripciones(DataTable inscripciones)
        {
            cmbInscription.DataSource = null;

            if (inscripciones == null || inscripciones.Rows.Count == 0)
            {
                cmbInscription.Items.Clear();
                return;
            }

            if (!inscripciones.Columns.Contains("InscriptionId"))
                throw new ArgumentException(
                    "La tabla debe incluir la columna InscriptionId.",
                    "inscripciones");

            string displayColumn =
                inscripciones.Columns.Contains("InscriptionDisplay")
                    ? "InscriptionDisplay"
                    : inscripciones.Columns.Contains("Description")
                        ? "Description"
                        : "InscriptionId";

            cmbInscription.DisplayMember = displayColumn;
            cmbInscription.ValueMember = "InscriptionId";
            cmbInscription.DataSource = inscripciones;
            cmbInscription.SelectedIndex = -1;
        }

        public void CargarFactura(
            string documentNumber,
            int? clientId,
            decimal? totalFactura,
            decimal? totalUtilizado,
            decimal? saldoDisponible)
        {
            txtDocumentNumber.Text = documentNumber ?? string.Empty;
            txtClientId.Text = clientId.HasValue
                ? clientId.Value.ToString()
                : string.Empty;

            txtInvoiceTotal.Text = FormatearMoneda(totalFactura);
            txtInvoiceUsed.Text = FormatearMoneda(totalUtilizado);
            txtInvoiceAvailable.Text = FormatearMoneda(saldoDisponible);
        }

        /// <summary>
        /// Recibe el resultado del SP de historial.
        /// La tabla debe incluir PayDetailsId para permitir seleccionar/cancelar una aplicación.
        /// </summary>
        public void CargarHistorialPagos(DataTable historial)
        {
            dgvPayments.DataSource = historial;

            if (dgvPayments.Columns.Contains("PayDetailsId"))
                dgvPayments.Columns["PayDetailsId"].Visible = false;

            FormatearColumnaMoneda("AmountApplied");
            FormatearColumnaMoneda("TotalPayment");
            FormatearColumnaMoneda("SaldoFacturaDisponible");

            if (dgvPayments.Columns.Contains("PayStatus"))
            {
                dgvPayments.Columns["PayStatus"].HeaderText = "Estado";
            }

            if (dgvPayments.Columns.Contains("DocumentNumber"))
            {
                dgvPayments.Columns["DocumentNumber"].HeaderText = "Factura";
                dgvPayments.Columns["DocumentNumber"].MinimumWidth = 120;
            }

            if (dgvPayments.Columns.Contains("InscriptionId"))
            {
                dgvPayments.Columns["InscriptionId"].HeaderText = "Inscripción";
                dgvPayments.Columns["InscriptionId"].Width = 95;
            }

            if (dgvPayments.Columns.Contains("AppliedAt"))
            {
                dgvPayments.Columns["AppliedAt"].HeaderText = "Fecha";
                dgvPayments.Columns["AppliedAt"].DefaultCellStyle.Format =
                    "dd/MM/yyyy";
                dgvPayments.Columns["AppliedAt"].Width = 100;
            }
        }

        public void LimpiarFactura()
        {
            txtDocumentNumber.Clear();
            txtClientId.Clear();
            txtInvoiceTotal.Clear();
            txtInvoiceUsed.Clear();
            txtInvoiceAvailable.Clear();
        }

        #endregion

        #region Eventos de la pantalla

        private void btnBuscarAlumno_Click(object sender, EventArgs e)
        {
            if (!StudentId.HasValue)
            {
                MessageBox.Show(
                    "Escribe un ID de alumno válido.",
                    "Dato requerido",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                txtStudentId.Focus();
                return;
            }

            if (BuscarAlumnoSolicitado == null)
            {
                MostrarAvisoFaltaConexion();
                return;
            }

            BuscarAlumnoSolicitado(this, EventArgs.Empty);
        }

        private void btnConsultarFactura_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(DocumentNumber))
            {
                MessageBox.Show(
                    "Escribe el número de factura.",
                    "Dato requerido",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                txtDocumentNumber.Focus();
                return;
            }

            if (ConsultarFacturaSolicitada == null)
            {
                MostrarAvisoFaltaConexion();
                return;
            }

            ConsultarFacturaSolicitada(this, EventArgs.Empty);
        }

        private void txtDocumentNumber_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar == (char)Keys.Enter)
            {
                e.Handled = true;
            }
        }

        private void btnGuardarPago_Click(object sender, EventArgs e)
        {
            if (!StudentId.HasValue)
            {
                MostrarValidacion("Busca primero al alumno.");
                return;
            }

            if (!InscriptionId.HasValue)
            {
                MostrarValidacion("Selecciona la inscripción a pagar.");
                cmbInscription.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(DocumentNumber))
            {
                MostrarValidacion("Escribe y consulta la factura.");
                txtDocumentNumber.Focus();
                return;
            }

            if (!ImportePago.HasValue || ImportePago.Value <= 0)
            {
                MostrarValidacion("El importe debe ser mayor que cero.");
                txtAmount.Focus();
                return;
            }

            if (cmbPayMethod.SelectedIndex <= 0 ||
                string.IsNullOrWhiteSpace(FormaPago))
            {
                MostrarValidacion("Selecciona la forma de pago.");
                cmbPayMethod.Focus();
                return;
            }

            if (ImportePago.Value > SaldoFacturaDisponible.GetValueOrDefault())
            {
                MostrarValidacion(
                    "El importe no puede superar el saldo disponible de la factura.");
                txtAmount.Focus();
                return;
            }

            if (SaldoInscripcion.HasValue &&
                ImportePago.Value > SaldoInscripcion.Value)
            {
                MostrarValidacion(
                    "El importe no puede superar el saldo pendiente de la inscripción.");
                txtAmount.Focus();
                return;
            }

            if (GuardarPagoSolicitado == null)
            {
                MostrarAvisoFaltaConexion();
                return;
            }

            GuardarPagoSolicitado(this, EventArgs.Empty);
        }

        private void btnCancelarPago_Click(object sender, EventArgs e)
        {
            if (!PayDetailsIdSeleccionado.HasValue)
            {
                MostrarValidacion(
                    "Selecciona un pago aplicado del historial.");
                return;
            }

            if (PagoSeleccionadoCancelado())
            {
                MostrarValidacion(
                    "El pago seleccionado ya está cancelado.");
                return;
            }

            DialogResult confirmacion = MessageBox.Show(
                "El pago se marcará como cancelado y se conservará en el historial. " +
                "Los saldos deberán recalcularse.\n\n¿Deseas continuar?",
                "Confirmar cancelación",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (confirmacion != DialogResult.Yes)
                return;

            if (CancelarPagoSolicitado == null)
            {
                MostrarAvisoFaltaConexion();
                return;
            }

            CancelarPagoSolicitado(this, EventArgs.Empty);
        }

        private void btnLimpiar_Click(object sender, EventArgs e)
        {
            LimpiarFactura();
            txtAmount.Clear();
            txtDescription.Clear();
            dtpPayDate.Value = DateTime.Today;
            cmbPayMethod.SelectedIndex = 0;
            ActualizarVistaPreviaSaldo();
        }

        private void txtAmount_TextChanged(object sender, EventArgs e)
        {
            ActualizarVistaPreviaSaldo();
        }

        private void btnExit_Click(object sender, EventArgs e)
        {
            if (SalirSolicitado != null)
                SalirSolicitado(this, EventArgs.Empty);
        }

        #endregion

        #region Funciones auxiliares

        private bool PagoSeleccionadoCancelado()
        {
            if (dgvPayments.SelectedRows.Count == 0 ||
                !dgvPayments.Columns.Contains("PayStatus"))
                return false;

            object valor =
                dgvPayments.SelectedRows[0].Cells["PayStatus"].Value;

            if (valor == null || valor == DBNull.Value)
                return false;

            int estado;
            if (int.TryParse(Convert.ToString(valor), out estado))
                return estado != 1;

            return Convert.ToString(valor)
                .IndexOf("CANCEL", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private void FormatearColumnaMoneda(string nombreColumna)
        {
            if (!dgvPayments.Columns.Contains(nombreColumna))
                return;

            dgvPayments.Columns[nombreColumna].DefaultCellStyle.Format = "C2";
            dgvPayments.Columns[nombreColumna].DefaultCellStyle.Alignment =
                DataGridViewContentAlignment.MiddleRight;
        }

        private void ActualizarVistaPreviaSaldo()
        {
            decimal? importe = LeerImporte(txtAmount.Text);

            if (!SaldoInscripcion.HasValue || !importe.HasValue)
            {
                lblBalanceAfterPayment.Text =
                    "Saldo después del pago: " +
                    FormatearMoneda(SaldoInscripcion);
                return;
            }

            decimal saldoRestante = SaldoInscripcion.Value - importe.Value;
            if (saldoRestante < 0m)
                saldoRestante = 0m;

            lblBalanceAfterPayment.Text =
                "Saldo después del pago: " +
                FormatearMoneda(saldoRestante);
        }

        private static decimal? LeerImporte(string texto)
        {
            decimal importe;

            if (decimal.TryParse(
                texto,
                NumberStyles.Currency,
                CultureInfo.CurrentCulture,
                out importe))
            {
                return importe;
            }

            return null;
        }

        private static string FormatearMoneda(decimal? importe)
        {
            return importe.HasValue
                ? importe.Value.ToString(
                    "C2",
                    CultureInfo.CurrentCulture)
                : string.Empty;
        }

        private static void MostrarValidacion(string mensaje)
        {
            MessageBox.Show(
                mensaje,
                "Revisa los datos",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }

        private static void MostrarAvisoFaltaConexion()
        {
            MessageBox.Show(
                "La pantalla está lista, pero falta conectar este evento con el procedimiento almacenado correspondiente.",
                "Conexión pendiente",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }

        #endregion

        private void txtStudentName_TextChanged(object sender, EventArgs e)
        {

        }

        private void lblSumStudentTitle_Click(object sender, EventArgs e)
        {

        }

        private void txtStudentId_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar != (char)Keys.Enter)
                return;

            e.Handled = true;

            if (!int.TryParse(txtStudentId.Text.Trim(), out int studentId) ||
                studentId <= 0)
            {
                _studentIdSeleccionado = null;
                MessageBox.Show("Ingresa un ID de alumno válido.");
                txtStudentId.Focus();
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
                    txtStudentName.Clear();
                    MessageBox.Show("No se encontró un alumno con ese ID.");
                    return;
                }

                DataRow alumno = ds.Tables[0].Rows[0];

                _seleccionandoAlumno = true;

                try
                {
                    _studentIdSeleccionado =
                        Convert.ToInt32(alumno["StudentId"]);

                    txtStudentId.Text =
                        _studentIdSeleccionado.Value.ToString();

                    txtStudentName.Text =
                        Convert.ToString(alumno["StudentName"]);
                }
                finally
                {
                    _seleccionandoAlumno = false;
                }

                CerrarVentanaBuscador();
                btnBuscarAlumno.Focus();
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
        private void CerrarVentanaBuscador()
        {
            if (_ventanaBuscador != null && !_ventanaBuscador.IsDisposed)
                _ventanaBuscador.Close();
        }
    }
}
