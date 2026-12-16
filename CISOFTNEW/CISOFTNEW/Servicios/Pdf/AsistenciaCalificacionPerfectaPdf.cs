using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace CISOFTNEW.Servicios.Pdf
{
    /// <summary>Qué alumnos incluye el reporte de asistencia y calificación perfecta.</summary>
    public enum FiltroPerfectos
    {
        /// <summary>Los que tienen asistencia perfecta o calificación perfecta (o las dos).</summary>
        Ambos,

        /// <summary>Todos los de asistencia perfecta, sin importar su calificación.</summary>
        SoloAsistencia,

        /// <summary>Todos los de calificación perfecta (que incluye la asistencia).</summary>
        SoloCalificacion
    }

    /// <summary>Alumno del reporte con lo que logró.</summary>
    public record AlumnoPerfecto(AlumnoDelGrupo Alumno, bool AsistenciaPerfecta, bool CalificacionPerfecta);

    /// <summary>Un grupo del reporte con sus alumnos que califican.</summary>
    public record GrupoPerfectos(Grupo Grupo, List<AlumnoPerfecto> Alumnos)
    {
        public string Curso => Grupo.Codigo > 0 ? Grupo.Codigo.ToString() : Grupo.Nombre;

        /// <summary>
        /// Alumnos del grupo con asistencia perfecta (0 faltas) y/o calificación perfecta (100 % en
        /// todas las columnas, incluida la asistencia), según el filtro.
        /// </summary>
        public static GrupoPerfectos Desde(Grupo grupo, CalificacionesGrupo datos, FiltroPerfectos filtro) => new(
            grupo,
            datos.Alumnos
                .Select(a => new AlumnoPerfecto(a.Alumno, datos.AsistenciaPerfecta(a), datos.CalificacionPerfecta(a)))
                .Where(a => filtro switch
                {
                    FiltroPerfectos.SoloAsistencia => a.AsistenciaPerfecta,
                    FiltroPerfectos.SoloCalificacion => a.CalificacionPerfecta,
                    _ => a.AsistenciaPerfecta || a.CalificacionPerfecta
                })
                .ToList());
    }

    /// <summary>
    /// Reporte interno "Asistencia y calificación perfecta" de los grupos evaluados de una etapa: por
    /// grupo, los alumnos con 0 faltas y/o con 100 en todo el bimestre. Usa el encabezado y el pie de
    /// los demás reportes (<see cref="PlantillaPdf"/>).
    /// </summary>
    public class AsistenciaCalificacionPerfectaPdf : IDocument
    {
        private readonly string _etapa;
        private readonly FiltroPerfectos _filtro;
        private readonly IReadOnlyList<GrupoPerfectos> _grupos;
        private readonly DateTime _generado;

        public AsistenciaCalificacionPerfectaPdf(string etapa, FiltroPerfectos filtro, IReadOnlyList<GrupoPerfectos> grupos, DateTime generado)
        {
            _etapa = etapa;
            _filtro = filtro;
            _grupos = grupos;
            _generado = generado;
        }

        private string Titulo => _filtro switch
        {
            FiltroPerfectos.SoloAsistencia => "ASISTENCIA PERFECTA",
            FiltroPerfectos.SoloCalificacion => "CALIFICACIÓN PERFECTA",
            _ => "ASISTENCIA Y CALIFICACIÓN PERFECTA"
        };

        public DocumentMetadata GetMetadata() => new()
        {
            Title = $"Asistencia y calificación perfecta {_etapa}",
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
            contenedor.PaddingBottom(10).Element(c => PlantillaPdf.Encabezado(c, Titulo, derecha => derecha
                .Text(t =>
                {
                    t.Span("ETAPA:  ").FontSize(11).Bold();
                    t.Span(_etapa).FontSize(13);
                })));
        }

        private void Contenido(IContainer contenedor)
        {
            var todos = _grupos.SelectMany(g => g.Alumnos).ToList();

            contenedor.Column(col =>
            {
                col.Item().Table(tabla =>
                {
                    tabla.ColumnsDefinition(c =>
                    {
                        c.ConstantColumn(24);    // No.
                        c.ConstantColumn(62);    // Matrícula
                        c.RelativeColumn();      // Nombre
                        c.ConstantColumn(56);    // Promedio
                        c.ConstantColumn(80);    // Asistencia perfecta
                        c.ConstantColumn(80);    // Calificación perfecta
                    });

                    // Se repite en cada hoja si la lista no cabe en una
                    tabla.Header(h =>
                    {
                        h.Cell().Element(TituloColumna).Text("No.");
                        h.Cell().Element(TituloColumna).Text("Matrícula");
                        h.Cell().Element(TituloColumna).Text("Nombre");
                        h.Cell().Element(TituloColumna).AlignRight().Text("Promedio");
                        h.Cell().Element(TituloColumna).AlignCenter().Text("Asistencia perfecta");
                        h.Cell().Element(TituloColumna).AlignCenter().Text("Calif. perfecta");
                    });

                    foreach (var g in _grupos)
                    {
                        // Renglón con los datos del grupo
                        tabla.Cell().ColumnSpan(6)
                            .Background(Colors.Grey.Lighten3)
                            .PaddingVertical(3)
                            .PaddingHorizontal(3)
                            .Text(t =>
                            {
                                t.ClampLines(1, "…");
                                t.Span($"{g.Curso}  {(g.Grupo.Codigo > 0 ? g.Grupo.Nombre : "")}").Bold();
                                t.Span($"   ·   {g.Grupo.Nivel}   ·   {g.Grupo.Maestro.ToUpperInvariant()}");
                                t.Span($"   ·   {g.Alumnos.Count} {(g.Alumnos.Count == 1 ? "alumno" : "alumnos")}");
                            });

                        if (g.Alumnos.Count == 0)
                        {
                            tabla.Cell().ColumnSpan(6).Element(Celda).Text("Ningún alumno de este grupo.").Italic().FontColor(Colors.Grey.Darken1);
                            continue;
                        }

                        for (int i = 0; i < g.Alumnos.Count; i++)
                        {
                            var a = g.Alumnos[i];
                            tabla.Cell().Element(Celda).Text((i + 1).ToString());
                            tabla.Cell().Element(Celda).Text(a.Alumno.Id.ToString());
                            tabla.Cell().Element(Celda).Text(t => { t.ClampLines(1, "…"); t.Span(a.Alumno.Nombre); });
                            tabla.Cell().Element(Celda).AlignRight().Text(a.Alumno.Promedio is decimal p ? $"{p:0.0}" : "");
                            tabla.Cell().Element(Celda).AlignCenter().Text(a.AsistenciaPerfecta ? "Sí" : "").Bold();
                            tabla.Cell().Element(Celda).AlignCenter().Text(a.CalificacionPerfecta ? "Sí" : "").Bold();
                        }
                    }
                });

                col.Item().PaddingTop(8).AlignRight().Text(t =>
                {
                    t.Span($"{_grupos.Count} {(_grupos.Count == 1 ? "grupo" : "grupos")}");
                    t.Span($"  ·  Asistencia perfecta: {todos.Count(a => a.AsistenciaPerfecta)}").Bold();
                    t.Span($"  ·  Calificación perfecta: {todos.Count(a => a.CalificacionPerfecta)}").Bold();
                });

                col.Item().PaddingTop(4).Text(
                        "Asistencia perfecta: 0 faltas en el bimestre. " +
                        "Calificación perfecta: 100 en todas las columnas de la evaluación, incluida la asistencia.")
                    .FontSize(8);
            });
        }

        private static IContainer TituloColumna(IContainer c) => c
            .BorderBottom(1)
            .BorderColor(Colors.Black)
            .PaddingVertical(3)
            .PaddingHorizontal(3)
            .DefaultTextStyle(t => t.FontSize(9).Bold());

        private static IContainer Celda(IContainer c) => c
            .BorderBottom(0.5f)
            .BorderColor(Colors.Grey.Lighten1)
            .PaddingVertical(3)
            .PaddingHorizontal(3);
    }
}
