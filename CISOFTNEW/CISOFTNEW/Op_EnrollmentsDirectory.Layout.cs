using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace CISOFTNEW
{
    partial class Op_EnrollmentsDirectory
    {
        private bool? _pagosDebajoDeDatos;
        private int _altoDatos;
        private int _altoPago;

        private int EscalarDiseno(int pixeles)
        {
            return (int)Math.Round(pixeles * pnlDatosGenerales.DeviceDpi / 96.0);
        }

        private void ConfigurarDisenoAdaptable()
        {
            pnlDatosGenerales.BackColor = pnlMain.BackColor;
            ConfigurarFilasAdaptables();
            PrepararEsquinas(pnlResumenInscripcion, 16);
            PrepararEsquinas(pnlDatosInscripcion, 20);
            PrepararEsquinas(pnlDatosPago, 20);
            PrepararEsquinas(pnlBottomAction, 15);

            pnlDatosGenerales.SizeChanged += AjustarDisenoInscripcion;
            AjustarDisenoInscripcion(this, EventArgs.Empty);
        }

        private void ConfigurarFilasAdaptables()
        {
            // Alturas compactas. Las filas no crecen con la pantalla.
            int tituloDatos = EscalarDiseno(42);
            int subtituloDatos = EscalarDiseno(32);
            int etiquetaDatos = EscalarDiseno(26);
            int campoDatos = EscalarDiseno(40);
            int tituloPago = EscalarDiseno(38);
            int subtituloPago = EscalarDiseno(30);
            int etiquetaPago = EscalarDiseno(26);
            int ayudaPago = EscalarDiseno(24);

            tlpInscripcionAlumno.SuspendLayout();
            tlpInscripcionAlumno.RowStyles.Clear();
            tlpInscripcionAlumno.RowStyles.Add(new RowStyle(SizeType.Absolute, tituloDatos));
            tlpInscripcionAlumno.RowStyles.Add(new RowStyle(SizeType.Absolute, subtituloDatos));
            for (int i = 0; i < 5; i++)
            {
                tlpInscripcionAlumno.RowStyles.Add(new RowStyle(SizeType.Absolute, etiquetaDatos));
                tlpInscripcionAlumno.RowStyles.Add(new RowStyle(SizeType.Absolute, campoDatos));
            }
            tlpInscripcionAlumno.RowStyles.Add(new RowStyle(SizeType.Absolute, 0F));
            tlpInscripcionAlumno.ResumeLayout(true);

            Label[] etiquetas = {
                lblDatoNoInscripcion, lblTipoAlumno, lblClientId,
                lblIdAlumno, lblNombreAlumno, lblDatoCurso, label1,
                lblEtapa, lblDatoNivel, lblDatoSalon,
                lblDatoFecInscripcion, lblDatoInicioCurso, lblDatoHorarioCurso
            };
            foreach (Label etiqueta in etiquetas)
                etiqueta.TextAlign = ContentAlignment.BottomLeft;

            tlpPagosInscripcion.RowStyles[0].Height = tituloPago;
            tlpPagosInscripcion.RowStyles[1].Height = subtituloPago;
            tlpCamposPago.SuspendLayout();
            tlpCamposPago.RowStyles.Clear();
            for (int i = 0; i < 7; i++)
            {
                tlpCamposPago.RowStyles.Add(new RowStyle(SizeType.Absolute, etiquetaPago));
                tlpCamposPago.RowStyles.Add(new RowStyle(SizeType.Absolute, ayudaPago));
            }
            tlpCamposPago.RowStyles.Add(new RowStyle(SizeType.Absolute, 0F));
            tlpCamposPago.ResumeLayout(true);

            // Incluye el relleno de las tarjetas y sus márgenes exteriores.
            _altoDatos = tituloDatos + subtituloDatos + 5 * (etiquetaDatos + campoDatos)
                + pnlDatosInscripcion.Padding.Vertical + pnlDatosInscripcion.Margin.Vertical
                + EscalarDiseno(4);
            _altoPago = tituloPago + subtituloPago + 7 * (etiquetaPago + ayudaPago)
                + pnlDatosPago.Padding.Vertical + pnlDatosPago.Margin.Vertical
                + pnlDatosPago1.Padding.Vertical + pnlDatosPago1.Margin.Vertical
                + EscalarDiseno(4);

            Label[] etiquetasPago = {
                lblFacturaPago, lblMontoOriginal, lblPagoInscripcion, lblCostoInscripcion,
                lblSaldoPendiente, lblMontoUtilizado, lblMontoDisponible
            };
            foreach (Label etiqueta in etiquetasPago)
                etiqueta.TextAlign = ContentAlignment.BottomLeft;

            Control[] importes = {
                txtFacturaSTGPlus, txtMontoOriginal, txtPagoCurso, txtCostoCurso,
                txtBalanceCurso, txtMontoUtilizado, txtMontoDisponible
            };
            foreach (Control importe in importes)
            {
                importe.Dock = DockStyle.None;
                importe.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
                importe.Margin = new Padding(EscalarDiseno(4), 0, EscalarDiseno(4), EscalarDiseno(3));
                importe.Height = EscalarDiseno(36);
            }
        }

        private static void PrepararEsquinas(Control panel, int radio)
        {
            void ActualizarRegion()
            {
                int ancho = panel.ClientSize.Width;
                int alto = panel.ClientSize.Height;
                if (ancho <= 0 || alto <= 0)
                    return;

                int r = Math.Min(radio, Math.Min(ancho, alto) / 2);
                if (r <= 0)
                    return;

                int d = r * 2;
                using (GraphicsPath forma = new GraphicsPath())
                {
                    forma.AddArc(0, 0, d, d, 180, 90);
                    forma.AddArc(ancho - d, 0, d, d, 270, 90);
                    forma.AddArc(ancho - d, alto - d, d, d, 0, 90);
                    forma.AddArc(0, alto - d, d, d, 90, 90);
                    forma.CloseFigure();

                    Region anterior = panel.Region;
                    panel.Region = new Region(forma);
                    anterior?.Dispose();
                }
            }

            panel.SizeChanged += (sender, e) => ActualizarRegion();
            ActualizarRegion();
        }

        private void AjustarDisenoInscripcion(object sender, EventArgs e)
        {
            bool apilar = pnlDatosGenerales.ClientSize.Width < EscalarDiseno(1050);
            if (_pagosDebajoDeDatos == apilar)
                return;

            _pagosDebajoDeDatos = apilar;
            pnlDatosGenerales.SuspendLayout();
            tlpDatosInscripcion.SuspendLayout();
            try
            {
                tlpDatosInscripcion.Controls.Clear();
                tlpDatosInscripcion.ColumnStyles.Clear();
                tlpDatosInscripcion.RowStyles.Clear();

                if (apilar)
                {
                    pnlDatosGenerales.AutoScroll = true;
                    tlpDatosInscripcion.ColumnCount = 1;
                    tlpDatosInscripcion.RowCount = 2;
                    tlpDatosInscripcion.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
                    tlpDatosInscripcion.RowStyles.Add(new RowStyle(SizeType.Absolute, _altoDatos));
                    tlpDatosInscripcion.RowStyles.Add(new RowStyle(SizeType.Absolute, _altoPago));
                    tlpDatosInscripcion.Controls.Add(pnlDatosInscripcion, 0, 0);
                    tlpDatosInscripcion.Controls.Add(pnlDatosPago, 0, 1);
                    tlpDatosInscripcion.Dock = DockStyle.Top;
                    tlpDatosInscripcion.MinimumSize = new Size(EscalarDiseno(650), _altoDatos + _altoPago);
                    tlpDatosInscripcion.Height = _altoDatos + _altoPago;
                }
                else
                {
                    int altoTarjetas = Math.Max(_altoDatos, _altoPago);
                    tlpDatosInscripcion.MinimumSize = new Size(0, altoTarjetas);
                    pnlDatosGenerales.AutoScroll = true;
                    pnlDatosGenerales.AutoScrollMinSize = Size.Empty;
                    tlpDatosInscripcion.ColumnCount = 2;
                    tlpDatosInscripcion.RowCount = 1;
                    tlpDatosInscripcion.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 67F));
                    tlpDatosInscripcion.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33F));
                    tlpDatosInscripcion.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
                    tlpDatosInscripcion.Controls.Add(pnlDatosInscripcion, 0, 0);
                    tlpDatosInscripcion.Controls.Add(pnlDatosPago, 1, 0);
                    tlpDatosInscripcion.Dock = DockStyle.Top;
                    tlpDatosInscripcion.Height = altoTarjetas;
                }
            }
            finally
            {
                tlpDatosInscripcion.ResumeLayout(true);
                pnlDatosGenerales.ResumeLayout(true);
            }
        }
    }
}
