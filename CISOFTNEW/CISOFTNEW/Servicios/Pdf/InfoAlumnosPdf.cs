using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace CISOFTNEW.Servicios.Pdf
{
    /// <summary>
    /// Reporte "Reporte de alumnos por periodo": matrícula, nombre, teléfono, dirección, colonia, ciudad,
    /// estado, correo, tipo de sangre y alergia de cada alumno.
    /// Antes era un recuadro por alumno como en el sistema anterior (≈10 por hoja); ahora es una tabla en
    /// hoja horizontal, un renglón por alumno (≈30 por hoja). Nada se recorta: si un dato no cabe, el
    /// renglón crece.
    /// </summary>
    public class InfoAlumnosPdf : IDocument
    {
        private readonly string _curso;
        private readonly IReadOnlyList<InfoAlumno> _alumnos;
        private readonly DateTime _generado;
        private readonly string? _grupo;

        /// <param name="curso">Código de la etapa ("202610"); el reporte original lo llama "Curso".</param>
        /// <param name="grupo">Grupo elegido ("1234 · 1A · MAESTRO"); null = todos los de la etapa.</param>
        public InfoAlumnosPdf(string curso, IReadOnlyList<InfoAlumno> alumnos, DateTime generado, string? grupo = null)
        {
            _curso = curso;
            _alumnos = alumnos;
            _generado = generado;
            _grupo = grupo;
        }

        public DocumentMetadata GetMetadata() => new()
        {
            Title = $"Reporte de alumnos por periodo {_curso}",
            Author = PlantillaPdf.Empresa,
            CreationDate = _generado
        };

        public void Compose(IDocumentContainer documento)
        {
            documento.Page(pagina =>
            {
                pagina.Size(PageSizes.Letter.Landscape());
                pagina.MarginTop(16);
                pagina.MarginBottom(24);
                pagina.MarginHorizontal(16);
                pagina.DefaultTextStyle(t => t.FontFamily(PlantillaPdf.Fuente).FontSize(8));

                pagina.Header().Element(Encabezado);
                pagina.Content().Element(Contenido);
                pagina.Footer().Element(c => PlantillaPdf.Pie(c, _generado));
            });
        }

        private void Encabezado(IContainer contenedor)
        {
            // El logotipo y el título solo van en la primera hoja; los nombres de columna (de la tabla) en todas
            contenedor.ShowOnce().PaddingBottom(8).Element(c => PlantillaPdf.Encabezado(
                c,
                "REPORTE DE ALUMNOS POR PERIÓDO",   // así viene en el reporte original
                derecha => derecha.Column(col =>
                {
                    col.Item().AlignRight().Text(t =>
                    {
                        t.Span("CURSO:  ").FontSize(11).Bold();
                        t.Span(_curso).FontSize(13);
                    });

                    if (_grupo is not null)
                        col.Item().AlignRight().Text(t =>
                        {
                            t.Span("GRUPO:  ").FontSize(9).Bold();
                            t.Span(_grupo).FontSize(9);
                        });
                })));
        }

        private void Contenido(IContainer contenedor)
        {
            // Arial Narrow (si está instalada) deja más datos en un renglón
            contenedor.DefaultTextStyle(t => t.FontFamily(PlantillaPdf.FuenteAngosta)).Column(col =>
            {
                col.Item().Table(tabla =>
                {
                    tabla.ColumnsDefinition(c =>
                    {
                        c.ConstantColumn(38);     // Matrícula
                        c.RelativeColumn(4);      // Nombre
                        c.ConstantColumn(46);     // Teléfono
                        c.RelativeColumn(2.8f);   // Dirección
                        c.RelativeColumn(2.8f);   // Colonia
                        c.RelativeColumn(1.1f);   // Ciudad
                        c.RelativeColumn(1.1f);   // Estado
                        c.RelativeColumn(3.2f);   // Correo
                        c.ConstantColumn(34);     // Tipo de sangre
                        c.RelativeColumn(1.6f);   // Alergia
                    });

                    // Se repite en cada hoja
                    tabla.Header(h =>
                    {
                        h.Cell().Element(Titulo).Text("Matrícula");
                        h.Cell().Element(Titulo).Text("Nombre");
                        h.Cell().Element(Titulo).Text("Teléfono");
                        h.Cell().Element(Titulo).Text("Dirección");
                        h.Cell().Element(Titulo).Text("Colonia");
                        h.Cell().Element(Titulo).Text("Ciudad");
                        h.Cell().Element(Titulo).Text("Estado");
                        h.Cell().Element(Titulo).Text("Correo");
                        h.Cell().Element(Titulo).Text("Sangre");
                        h.Cell().Element(Titulo).Text("Alergías");   // así viene en el original
                    });

                    for (int i = 0; i < _alumnos.Count; i++)
                    {
                        var a = _alumnos[i];
                        bool par = i % 2 == 1;   // renglones alternados para seguir la fila con la vista

                        // ShowEntire: un renglón nunca se parte entre dos hojas
                        IContainer Celda(IContainer c) => c
                            .ShowEntire()
                            .Background(par ? Colors.Grey.Lighten4 : Colors.White)
                            .BorderBottom(0.5f)
                            .BorderColor(Colors.Grey.Lighten1)
                            .PaddingVertical(2.5f)
                            .PaddingHorizontal(2.5f);

                        tabla.Cell().Element(Celda).Text(a.Matricula);
                        tabla.Cell().Element(Celda).Text(a.Nombre);
                        tabla.Cell().Element(Celda).Text(a.Telefono ?? "");
                        tabla.Cell().Element(Celda).Text(a.Direccion ?? "");
                        tabla.Cell().Element(Celda).Text(a.Colonia ?? "");
                        tabla.Cell().Element(Celda).Text(a.Ciudad ?? "");
                        tabla.Cell().Element(Celda).Text(a.Estado ?? "");
                        tabla.Cell().Element(Celda).Text(a.Correo ?? "");
                        tabla.Cell().Element(Celda).Text(a.TipoSangre ?? "");
                        tabla.Cell().Element(Celda).Text(a.Alergia ?? "");
                    }
                });

                col.Item().PaddingTop(6).AlignRight()
                    .Text($"{_alumnos.Count} {(_alumnos.Count == 1 ? "alumno" : "alumnos")}")
                    .FontSize(9).Bold();
            });
        }

        private static IContainer Titulo(IContainer c) => c
            .BorderBottom(1)
            .BorderColor(Colors.Black)
            .PaddingVertical(3)
            .PaddingHorizontal(2.5f)
            .DefaultTextStyle(t => t.FontSize(8.5f).Bold());
    }
}
