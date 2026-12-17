using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace CISOFTNEW.Servicios.Pdf
{
    /// <summary>
    /// Reporte de pagos: un renglón por abono, aplicado o cancelado, con alumno, inscripción,
    /// factura, importe, fecha y estatus. Al final, el total aplicado y el cancelado.
    /// Copia el formato de inspo/bocetos de pantallas/Reporte de pagos 2.jpeg.
    /// </summary>
    public class PagosPdf : IDocument
    {
        // Anchos de las columnas (la de Nombre toma lo que sobra)
        private const float AnchoAlumno = 62;
        private const float AnchoInscripcion = 78;
        private const float AnchoFactura = 78;
        private const float AnchoPago = 62;
        private const float AnchoFecha = 72;
        private const float AnchoEstatus = 68;

        private readonly IReadOnlyList<PagoReporte> _pagos;
        private readonly string _filtros;
        private readonly DateTime _generado;

        /// <param name="filtros">Qué se eligió ("Periodo 202701 · Grupo 1B - 1"); va a la derecha de la fecha.</param>
        public PagosPdf(IReadOnlyList<PagoReporte> pagos, string filtros, DateTime generado)
        {
            _pagos = pagos;
            _filtros = filtros;
            _generado = generado;
        }

        /// <summary>"$1,300" o "$1,300.05": los centavos solo si hay.</summary>
        public static string Dinero(decimal importe) =>
            importe.ToString("$#,##0.##", PlantillaPdf.Espanol);

        public DocumentMetadata GetMetadata() => new()
        {
            Title = "Reporte de pagos",
            Author = "Grupo SOCOADA",
            CreationDate = _generado
        };

        public void Compose(IDocumentContainer documento)
        {
            documento.Page(pagina =>
            {
                pagina.Size(PageSizes.Letter);
                pagina.MarginTop(20);
                pagina.MarginBottom(30);
                pagina.MarginHorizontal(20);
                pagina.DefaultTextStyle(t => t.FontFamily(PlantillaPdf.Fuente).FontSize(9));

                pagina.Header().Element(Encabezado);
                pagina.Content().Element(Contenido);
                pagina.Footer().Element(c => PlantillaPdf.Pie(c, _generado));
            });
        }

        private void Encabezado(IContainer contenedor)
        {
            contenedor.Column(col =>
            {
                // Logotipo, títulos y fecha solo en la primera hoja; los nombres de columna en todas
                col.Item().ShowOnce().Column(primera =>
                {
                    primera.Item().Row(fila =>
                    {
                        fila.ConstantItem(150)
                            .Height(75)
                            .AlignLeft()
                            .Image(PlantillaPdf.Logo)
                            .FitArea();

                        fila.RelativeItem().AlignMiddle().Column(titulos =>
                        {
                            titulos.Item().AlignCenter().Text("Grupo SOCOADA").FontSize(20).Bold();
                            titulos.Item().PaddingTop(4).AlignCenter().Text("Centro de Idiomas").FontSize(12).Bold();
                            titulos.Item().PaddingTop(2).AlignCenter().Text("Reporte de Pagos").FontSize(12).Bold();
                        });

                        // Mismo ancho que el logo para que los títulos queden centrados en la hoja
                        fila.ConstantItem(150);
                    });

                    primera.Item().PaddingTop(8).Row(fila =>
                    {
                        fila.AutoItem().Text(_generado.ToString("dd/MM/yyyy")).FontSize(12).Bold();
                        fila.RelativeItem().AlignRight().AlignBottom().Text(_filtros).FontSize(8);
                    });
                });

                col.Item().PaddingTop(2).LineHorizontal(1.2f).LineColor(Colors.Black);

                col.Item().PaddingTop(3).PaddingBottom(3).DefaultTextStyle(t => t.Bold().FontSize(10)).Row(fila =>
                {
                    fila.ConstantItem(AnchoAlumno).Text("Id del Alumno");
                    fila.RelativeItem().PaddingLeft(6).Text("Nombre");
                    fila.ConstantItem(AnchoInscripcion).AlignCenter().Text("Id de Inscripción");
                    fila.ConstantItem(AnchoFactura).AlignCenter().Text("Factura");
                    fila.ConstantItem(AnchoPago).AlignCenter().Text("Pago");
                    fila.ConstantItem(AnchoFecha).AlignCenter().Text("Fecha de pago");
                    fila.ConstantItem(AnchoEstatus).AlignCenter().Text("Estatus");
                });
            });
        }

        private void Contenido(IContainer contenedor)
        {
            contenedor.Column(col =>
            {
                foreach (var p in _pagos)
                {
                    col.Item().PaddingVertical(1).Row(fila =>
                    {
                        fila.ConstantItem(AnchoAlumno).AlignCenter().Text(p.Matricula.ToString());
                        fila.RelativeItem().PaddingLeft(6).Text(p.Nombre.ToUpperInvariant());
                        fila.ConstantItem(AnchoInscripcion).AlignCenter().Text(p.InscripcionId.ToString());
                        fila.ConstantItem(AnchoFactura).AlignCenter().Text(p.Factura);
                        fila.ConstantItem(AnchoPago).AlignCenter().Text(Dinero(p.Importe));
                        fila.ConstantItem(AnchoFecha).AlignCenter().Text(p.Fecha?.ToString("dd/MM/yyyy") ?? "");
                        fila.ConstantItem(AnchoEstatus).AlignCenter().Text(p.Estatus);
                    });
                }

                // Totales: los cancelados no suman al aplicado
                var aplicados = _pagos.Where(p => p.Aplicado).ToList();
                var cancelados = _pagos.Where(p => !p.Aplicado).ToList();

                col.Item().PaddingTop(10).LineHorizontal(1).LineColor(Colors.Black);

                col.Item().PaddingTop(4).AlignRight().Column(totales =>
                {
                    Total(totales.Item(), $"Total aplicado ({aplicados.Count}):", aplicados.Sum(p => p.Importe), negrita: true);

                    if (cancelados.Count > 0)
                        Total(totales.Item(), $"Cancelado ({cancelados.Count}):", cancelados.Sum(p => p.Importe), negrita: false);
                });
            });
        }

        private static void Total(IContainer contenedor, string etiqueta, decimal importe, bool negrita)
        {
            contenedor.Row(fila =>
            {
                var texto = fila.ConstantItem(130).AlignRight().Text(etiqueta);
                var valor = fila.ConstantItem(80).AlignRight().Text(Dinero(importe));

                if (negrita)
                {
                    texto.Bold();
                    valor.Bold();
                }
            });
        }
    }
}
