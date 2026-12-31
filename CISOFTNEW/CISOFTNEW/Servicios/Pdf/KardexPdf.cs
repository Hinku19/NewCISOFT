using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace CISOFTNEW.Servicios.Pdf
{
    /// <summary>
    /// Kardex del alumno: todos los grupos en los que ha estado (sin inscripciones canceladas), del
    /// periodo más antiguo al más reciente, con ciclo, grupo, nivel, maestro, horario, salón, fecha de
    /// inscripción y promedio final. Hoja carta vertical. Usa el encabezado y el pie de los demás
    /// reportes (<see cref="PlantillaPdf"/>).
    /// </summary>
    public class KardexPdf : IDocument
    {
        private readonly Alumno _alumno;
        private readonly IReadOnlyList<RenglonKardex> _renglones;
        private readonly DateTime _generado;

        public KardexPdf(Alumno alumno, IReadOnlyList<RenglonKardex> renglones, DateTime generado)
        {
            _alumno = alumno;
            _renglones = renglones;
            _generado = generado;
        }

        public DocumentMetadata GetMetadata() => new()
        {
            Title = $"Kardex {_alumno.Matricula} {_alumno.NombreCompleto}",
            Author = PlantillaPdf.Empresa,
            CreationDate = _generado
        };

        public void Compose(IDocumentContainer documento)
        {
            documento.Page(pagina =>
            {
                pagina.Size(PageSizes.Letter);
                pagina.MarginTop(20);
                pagina.MarginBottom(30);
                pagina.MarginLeft(18);
                pagina.MarginRight(22);
                pagina.DefaultTextStyle(t => t.FontFamily(PlantillaPdf.Fuente).FontSize(9));

                pagina.Header().Element(Encabezado);

                pagina.Content().Column(col =>
                {
                    col.Item().Element(Datos);
                    col.Item().PaddingTop(12).Element(Grupos);
                    col.Item().PaddingTop(8).Element(Resumen);
                });

                pagina.Footer().Element(c => PlantillaPdf.Pie(c, _generado));
            });
        }

        private void Encabezado(IContainer contenedor)
        {
            // El logotipo y el título solo van en la primera hoja; los nombres de columna (de la tabla) en todas
            contenedor.ShowOnce().PaddingBottom(10).Element(c => PlantillaPdf.Encabezado(
                c,
                "KARDEX DEL ALUMNO",
                derecha => derecha.Text(t =>
                {
                    t.Span("MATRÍCULA:  ").FontSize(11).Bold();
                    t.Span(_alumno.Matricula ?? "").FontSize(13);
                })));
        }

        private void Datos(IContainer contenedor)
        {
            contenedor
                .Border(1)
                .BorderColor(Colors.Black)
                .PaddingHorizontal(6)
                .PaddingVertical(5)
                .Column(col =>
                {
                    col.Spacing(4);

                    col.Item().Row(fila =>
                    {
                        fila.ConstantItem(150).Element(c => Campo(c, "Matrícula:", _alumno.Matricula));
                        fila.RelativeItem().Element(c => Campo(c, "Alumno:", _alumno.NombreCompleto.ToUpperInvariant()));
                    });

                    col.Item().Row(fila =>
                    {
                        fila.ConstantItem(150).Element(c => Campo(c, "Nivel actual:", _alumno.Nivel ?? "Sin nivel"));
                        fila.RelativeItem().Element(c => Campo(c, "Estatus:", _alumno.Graduado
                            ? $"Graduado el {_alumno.FechaGraduacion:dd/MM/yyyy}"
                            : _alumno.Activo ? "Activo" : "Inactivo"));
                    });
                });
        }

        private void Grupos(IContainer contenedor)
        {
            if (_renglones.Count == 0)
            {
                contenedor.PaddingVertical(20).AlignCenter()
                    .Text("El alumno no tiene grupos registrados.").Italic();
                return;
            }

            contenedor.Table(tabla =>
            {
                tabla.ColumnsDefinition(c =>
                {
                    c.ConstantColumn(46);       // Ciclo
                    c.RelativeColumn(2.6f);     // Grupo
                    c.ConstantColumn(46);       // Nivel
                    c.RelativeColumn(2.4f);     // Maestro
                    c.ConstantColumn(66);       // Horario
                    c.RelativeColumn(1.4f);     // Salón
                    c.ConstantColumn(58);       // Fecha de inscripción
                    c.ConstantColumn(50);       // Promedio
                });

                // Se repite en cada hoja
                tabla.Header(h =>
                {
                    h.Cell().Element(Titulo).Text("Ciclo");
                    h.Cell().Element(Titulo).Text("Grupo");
                    h.Cell().Element(Titulo).Text("Nivel");
                    h.Cell().Element(Titulo).Text("Maestro");
                    h.Cell().Element(Titulo).Text("Horario");
                    h.Cell().Element(Titulo).Text("Salón");
                    h.Cell().Element(Titulo).Text("Inscripción");
                    h.Cell().Element(Titulo).AlignRight().Text("Promedio");
                });

                for (int i = 0; i < _renglones.Count; i++)
                {
                    var r = _renglones[i];
                    bool par = i % 2 == 1;   // renglones alternados para seguir la fila con la vista

                    // ShowEntire: un renglón nunca se parte entre dos hojas
                    IContainer Celda(IContainer c) => c
                        .ShowEntire()
                        .Background(par ? Colors.Grey.Lighten4 : Colors.White)
                        .BorderBottom(0.5f)
                        .BorderColor(Colors.Grey.Lighten1)
                        .PaddingVertical(4)
                        .PaddingHorizontal(3);

                    tabla.Cell().Element(Celda).Text(r.Periodo ?? "");
                    tabla.Cell().Element(Celda).Text(TextoGrupo(r));
                    tabla.Cell().Element(Celda).Text(r.Nivel ?? "");
                    tabla.Cell().Element(Celda).Text((r.Maestro ?? "").ToUpperInvariant());
                    tabla.Cell().Element(Celda).Text(Horario(r));
                    tabla.Cell().Element(Celda).Text(r.Salon ?? "");
                    tabla.Cell().Element(Celda).Text(r.FechaInscripcion?.ToString("dd/MM/yyyy") ?? "");
                    tabla.Cell().Element(Celda).AlignRight().Text(t => Promedio(t, r));
                }
            });
        }

        private void Resumen(IContainer contenedor)
        {
            bool parciales = _renglones.Any(r => r.Promedio is not null && !r.PromedioCompleto);

            contenedor.Row(fila =>
            {
                fila.RelativeItem().Text(t =>
                {
                    if (parciales)
                        t.Line("* Promedio parcial: le faltan calificaciones (se calcula con los rubros capturados).").FontSize(8);

                    // t.Span($"Calificación mínima aprobatoria: {ServicioEvaluaciones.Minima:0}. ").FontSize(8);
                    // t.Span("— = grupo sin evaluación capturada.").FontSize(8);
                });

                fila.ConstantItem(150).AlignRight();
                    // .Text($"{_renglones.Count} {(_renglones.Count == 1 ? "grupo cursado" : "grupos cursados")}")
                    // .FontSize(9).Bold();
            });
        }

        /// <summary>"85.0", "72.5*" (parcial) o "—"; en rojo si no llega a la mínima.</summary>
        private static void Promedio(TextDescriptor t, RenglonKardex r)
        {
            if (r.Promedio is not decimal p)
            {
                t.Span("—");
                return;
            }

            var texto = t.Span($"{p:0.0}{(r.PromedioCompleto ? "" : "*")}").Bold();
            if (p < ServicioEvaluaciones.Minima)
                texto.FontColor(Colors.Red.Darken2);
        }

        /// <summary>"20270101 · 1B - 1"; solo el nombre si no tiene código; "Sin grupo" si se eliminó.</summary>
        private static string TextoGrupo(RenglonKardex r) =>
            r.Grupo is null
                ? "Sin grupo"
                : r.CodigoGrupo is int codigo && codigo > 0 ? $"{codigo} · {r.Grupo}" : r.Grupo;

        /// <summary>"09:00 a 10:30"; solo el inicio si no tiene fin; "" si no tiene horario.</summary>
        private static string Horario(RenglonKardex r) =>
            r.HoraInicio is null
                ? ""
                : r.HoraFin is null
                    ? $"{r.HoraInicio:HH:mm}"
                    : $"{r.HoraInicio:HH:mm} a {r.HoraFin:HH:mm}";

        private static IContainer Titulo(IContainer c) => c
            .BorderBottom(1)
            .BorderColor(Colors.Black)
            .PaddingVertical(4)
            .PaddingHorizontal(3)
            .DefaultTextStyle(t => t.FontSize(9).Bold());

        private static void Campo(IContainer contenedor, string etiqueta, string? valor)
        {
            contenedor.PaddingRight(4).Text(t =>
            {
                t.ClampLines(1, "");
                t.Span(etiqueta + " ").Bold();
                t.Span(valor ?? "");
            });
        }
    }
}
