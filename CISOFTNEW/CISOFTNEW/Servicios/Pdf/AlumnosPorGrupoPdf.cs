using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace CISOFTNEW.Servicios.Pdf
{
    /// <summary>Un grupo del reporte con sus alumnos.</summary>
    public record GrupoConAlumnos(Grupo Grupo, List<AlumnoDelGrupo> Alumnos)
    {
        /// <summary>Código del grupo ("20260801"); si no tiene, su nombre.</summary>
        public string Curso => Grupo.Codigo > 0 ? Grupo.Codigo.ToString() : Grupo.Nombre;
    }

    /// <summary>
    /// Reporte "Alumnos por grupo": cada grupo en su propia hoja, con sus datos (nivel, horario, maestro,
    /// salón, estado de la evaluación) y la lista de alumnos con matrícula, teléfono, correo y promedio
    /// del bimestre. Usa el encabezado y el pie de los demás reportes (<see cref="PlantillaPdf"/>).
    /// </summary>
    public class AlumnosPorGrupoPdf : IDocument
    {
        private readonly string _etapa;
        private readonly IReadOnlyList<GrupoConAlumnos> _grupos;
        private readonly DateTime _generado;

        public AlumnosPorGrupoPdf(string etapa, IReadOnlyList<GrupoConAlumnos> grupos, DateTime generado)
        {
            _etapa = etapa;
            _grupos = grupos;
            _generado = generado;
        }

        public DocumentMetadata GetMetadata() => new()
        {
            Title = $"Alumnos por grupo {_etapa}",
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
                pagina.Content().Element(Contenido);
                pagina.Footer().Element(c => PlantillaPdf.Pie(c, _generado));
            });
        }

        private void Encabezado(IContainer contenedor)
        {
            contenedor.PaddingBottom(10).Element(c => PlantillaPdf.Encabezado(c, "ALUMNOS POR GRUPO", derecha => derecha
                .Text(t =>
                {
                    t.Span("ETAPA:  ").FontSize(11).Bold();
                    t.Span(_etapa).FontSize(13);
                })));
        }

        private void Contenido(IContainer contenedor)
        {
            contenedor.Column(col =>
            {
                for (int i = 0; i < _grupos.Count; i++)
                {
                    if (i > 0)
                        col.Item().PageBreak();   // cada grupo empieza en hoja nueva

                    var grupo = _grupos[i];
                    col.Item().Element(c => DatosGrupo(c, grupo));
                    col.Item().PaddingTop(8).Element(c => Lista(c, grupo.Alumnos));
                    col.Item().Element(c => Totales(c, grupo.Alumnos));
                }
            });
        }

        private static void DatosGrupo(IContainer contenedor, GrupoConAlumnos g)
        {
            contenedor
                .Border(1)
                .BorderColor(Colors.Black)
                .PaddingHorizontal(6)
                .PaddingVertical(4)
                .Column(col =>
                {
                    col.Spacing(3);

                    col.Item().Row(fila =>
                    {
                        fila.RelativeItem(3).Element(c => Campo(c, "Grupo:", $"{g.Curso}  {(g.Grupo.Codigo > 0 ? g.Grupo.Nombre : "")}".Trim()));
                        fila.RelativeItem(2).Element(c => Campo(c, "Nivel:", g.Grupo.Nivel));
                        fila.RelativeItem(3).Element(c => Campo(c, "Horario:", Horario(g.Grupo)));
                    });

                    col.Item().Row(fila =>
                    {
                        fila.RelativeItem(3).Element(c => Campo(c, "Maestro:", g.Grupo.Maestro.ToUpperInvariant()));
                        fila.RelativeItem(2).Element(c => Campo(c, "Salón:", g.Grupo.Salon));
                        fila.RelativeItem(3).Element(c => Campo(c, "Evaluación:", g.Grupo.Evaluacion switch
                        {
                            EstadoEvaluacion.Evaluado => "Evaluado",
                            EstadoEvaluacion.EnProceso => "En proceso (promedios sin cerrar)",
                            _ => "Sin evaluar"
                        }));
                    });
                });
        }

        private static void Lista(IContainer contenedor, List<AlumnoDelGrupo> alumnos)
        {
            contenedor.Table(tabla =>
            {
                tabla.ColumnsDefinition(c =>
                {
                    c.ConstantColumn(24);    // No.
                    c.ConstantColumn(58);    // Matrícula
                    c.RelativeColumn(5);     // Nombre
                    c.ConstantColumn(78);    // Teléfono
                    c.RelativeColumn(4);     // Correo
                    c.ConstantColumn(60);    // Promedio
                });

                // Se repite en cada hoja si la lista no cabe en una
                tabla.Header(h =>
                {
                    h.Cell().Element(Titulo).Text("No.");
                    h.Cell().Element(Titulo).Text("Matrícula");
                    h.Cell().Element(Titulo).Text("Nombre");
                    h.Cell().Element(Titulo).Text("Teléfono");
                    h.Cell().Element(Titulo).Text("Correo");
                    h.Cell().Element(Titulo).AlignRight().Text("Promedio");
                });

                for (int i = 0; i < alumnos.Count; i++)
                {
                    var a = alumnos[i];
                    tabla.Cell().Element(Celda).Text((i + 1).ToString());
                    tabla.Cell().Element(Celda).Text(a.Id.ToString());
                    tabla.Cell().Element(Celda).Text(t => { t.ClampLines(1, "…"); t.Span(a.Nombre); });
                    tabla.Cell().Element(Celda).Text(t => { t.ClampLines(1, "…"); t.Span(a.Telefono ?? ""); });
                    tabla.Cell().Element(Celda).Text(t => { t.ClampLines(1, "…"); t.Span(a.Correo ?? ""); });
                    tabla.Cell().Element(Celda).AlignRight().Text(t =>
                    {
                        if (a.Promedio is not decimal p)
                            return;

                        var texto = t.Span($"{p:0.0}{(a.PromedioCompleto ? "" : "*")}");
                        if (p < ServicioEvaluaciones.Minima)
                            texto.Bold();   // reprobado
                    });
                }
            });

            static IContainer Titulo(IContainer c) => c
                .BorderBottom(1)
                .BorderColor(Colors.Black)
                .PaddingVertical(3)
                .PaddingHorizontal(3)
                .DefaultTextStyle(t => t.FontSize(10).Bold());

            static IContainer Celda(IContainer c) => c
                .BorderBottom(0.5f)
                .BorderColor(Colors.Grey.Lighten1)
                .PaddingVertical(3)
                .PaddingHorizontal(3);
        }

        private static void Totales(IContainer contenedor, List<AlumnoDelGrupo> alumnos)
        {
            var conPromedio = alumnos.Where(a => a.Promedio is not null).ToList();

            contenedor.PaddingTop(6).Column(col =>
            {
                col.Item().Row(fila =>
                {
                    fila.RelativeItem().Text(t =>
                    {
                        if (alumnos.Any(a => a.Promedio is not null && !a.PromedioCompleto))
                            t.Span("* Promedio parcial: le faltan calificaciones por capturar.   ").FontSize(8);

                        if (conPromedio.Count > 0)
                            t.Span($"Promedio en negritas: menor a {ServicioEvaluaciones.Minima:0}.").FontSize(8);
                    });

                    fila.ConstantItem(150).AlignRight().Text(t =>
                    {
                        t.Span("Total:  ").Bold();
                        t.Span($"{alumnos.Count} {(alumnos.Count == 1 ? "alumno" : "alumnos")}").Bold();
                    });
                });

                if (conPromedio.Count > 0)
                {
                    decimal promedio = Math.Round(conPromedio.Average(a => a.Promedio!.Value), 1, MidpointRounding.AwayFromZero);
                    int aprobados = conPromedio.Count(a => a.Promedio >= ServicioEvaluaciones.Minima);

                    col.Item().AlignRight().Text($"Promedio del grupo: {promedio:0.0} · Aprobados: {aprobados} de {conPromedio.Count}");
                }
            });
        }

        private static string Horario(Grupo g) =>
            g.HoraInicio is null
                ? ""
                : g.HoraFin is null
                    ? PlantillaPdf.Hora(g.HoraInicio)
                    : $"{PlantillaPdf.Hora(g.HoraInicio)} a {PlantillaPdf.Hora(g.HoraFin)}";

        /// <summary>Etiqueta en negritas y el valor junto; lo que no cabe en un renglón se recorta.</summary>
        private static void Campo(IContainer contenedor, string etiqueta, string? valor)
        {
            contenedor.PaddingRight(4).Text(t =>
            {
                t.ClampLines(1, "");
                t.Span(etiqueta + " ").FontSize(10).Bold();
                t.Span(valor ?? "");
            });
        }
    }
}
