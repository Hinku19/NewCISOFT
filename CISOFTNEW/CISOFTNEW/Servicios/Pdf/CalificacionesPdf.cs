using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace CISOFTNEW.Servicios.Pdf
{
    /// <summary>Cómo se agrupa el reporte de calificaciones.</summary>
    public enum ModoCalificaciones
    {
        /// <summary>Cada grupo en su hoja: alumnos con lo que sacaron en cada rubro y su promedio.</summary>
        PorAlumno,

        /// <summary>Una sola tabla con el promedio, aprobados y reprobados de cada grupo.</summary>
        PorGrupo
    }

    /// <summary>Un grupo del reporte de calificaciones con sus rubros y alumnos.</summary>
    public record GrupoCalificado(Grupo Grupo, CalificacionesGrupo Datos)
    {
        /// <summary>Código del grupo ("20260801"); si no tiene, su nombre.</summary>
        public string Curso => Grupo.Codigo > 0 ? Grupo.Codigo.ToString() : Grupo.Nombre;

        public List<decimal> Promedios => Datos.Alumnos
            .Select(a => a.Alumno.Promedio)
            .OfType<decimal>()
            .ToList();

        /// <summary>Promedio de los promedios de sus alumnos; null = ninguno tiene promedio.</summary>
        public decimal? Promedio => Promedios.Count == 0
            ? null
            : Math.Round(Promedios.Average(), 1, MidpointRounding.AwayFromZero);

        public int Aprobados => Promedios.Count(p => p >= ServicioEvaluaciones.Minima);

        public int Reprobados => Promedios.Count(p => p < ServicioEvaluaciones.Minima);
    }

    /// <summary>
    /// Reporte "Calificaciones" de los grupos evaluados de una etapa, por alumno (desglose de rubros,
    /// un grupo por hoja) o por grupo (resumen comparativo). Usa el encabezado y el pie de los demás
    /// reportes (<see cref="PlantillaPdf"/>).
    /// </summary>
    public class CalificacionesPdf : IDocument
    {
        // Con más rubros que estos, la hoja del grupo va horizontal para que quepan
        private const int RubrosEnVertical = 5;

        private readonly string _etapa;
        private readonly ModoCalificaciones _modo;
        private readonly IReadOnlyList<GrupoCalificado> _grupos;
        private readonly DateTime _generado;

        public CalificacionesPdf(string etapa, ModoCalificaciones modo, IReadOnlyList<GrupoCalificado> grupos, DateTime generado)
        {
            _etapa = etapa;
            _modo = modo;
            _grupos = grupos;
            _generado = generado;
        }

        private string TituloReporte => _modo == ModoCalificaciones.PorAlumno
            ? "CALIFICACIONES POR ALUMNO"
            : "CALIFICACIONES POR GRUPO";

        public DocumentMetadata GetMetadata() => new()
        {
            Title = $"Calificaciones {_etapa}",
            Author = PlantillaPdf.Empresa,
            CreationDate = _generado
        };

        public void Compose(IDocumentContainer documento)
        {
            if (_modo == ModoCalificaciones.PorGrupo)
            {
                Hoja(documento, PageSizes.Letter, Resumen);
                return;
            }

            // Una hoja por grupo; cada una con la orientación que le acomode a sus rubros
            foreach (var grupo in _grupos)
            {
                var tamano = grupo.Datos.Columnas.Count > RubrosEnVertical ? PageSizes.Letter.Landscape() : PageSizes.Letter;
                Hoja(documento, tamano, c => Grupo(c, grupo));
            }
        }

        private void Hoja(IDocumentContainer documento, PageSize tamano, Action<IContainer> contenido)
        {
            documento.Page(pagina =>
            {
                pagina.Size(tamano);
                pagina.MarginTop(20);
                pagina.MarginBottom(30);
                pagina.MarginLeft(18);
                pagina.MarginRight(22);
                pagina.DefaultTextStyle(t => t.FontFamily(PlantillaPdf.Fuente).FontSize(9));

                pagina.Header().Element(Encabezado);
                pagina.Content().Element(contenido);
                pagina.Footer().Element(c => PlantillaPdf.Pie(c, _generado));
            });
        }

        private void Encabezado(IContainer contenedor)
        {
            contenedor.PaddingBottom(10).Element(c => PlantillaPdf.Encabezado(c, TituloReporte, derecha => derecha
                .Text(t =>
                {
                    t.Span("ETAPA:  ").FontSize(11).Bold();
                    t.Span(_etapa).FontSize(13);
                })));
        }

        // ---------- Por alumno ----------

        private static void Grupo(IContainer contenedor, GrupoCalificado g)
        {
            contenedor.Column(col =>
            {
                col.Item().Element(c => DatosGrupo(c, g));
                col.Item().PaddingTop(8).Element(c => Lista(c, g));
                col.Item().Element(c => Totales(c, g));
            });
        }

        private static void DatosGrupo(IContainer contenedor, GrupoCalificado g)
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
                        fila.RelativeItem(3).Element(c => Campo(c, "Promedio del grupo:", g.Promedio is decimal p ? $"{p:0.0}" : "—"));
                    });
                });
        }

        private static void Lista(IContainer contenedor, GrupoCalificado g)
        {
            var columnas = g.Datos.Columnas;
            var alumnos = g.Datos.Alumnos;

            contenedor.Table(tabla =>
            {
                tabla.ColumnsDefinition(c =>
                {
                    c.ConstantColumn(24);    // No.
                    c.ConstantColumn(58);    // Matrícula
                    c.RelativeColumn(5);     // Nombre
                    foreach (var _ in columnas)
                        c.ConstantColumn(66);
                    c.ConstantColumn(54);    // Promedio
                });

                // Se repite en cada hoja si la lista no cabe en una
                tabla.Header(h =>
                {
                    h.Cell().Element(Titulo).AlignBottom().Text("No.");
                    h.Cell().Element(Titulo).AlignBottom().Text("Matrícula");
                    h.Cell().Element(Titulo).AlignBottom().Text("Nombre");

                    foreach (var columna in columnas)
                    {
                        h.Cell().Element(Titulo).AlignBottom().AlignCenter().Text(t =>
                        {
                            t.AlignCenter();
                            t.Line(columna.Nombre).FontSize(8);
                            t.Span(columna.EsAsistencia
                                    ? $"({columna.Ponderacion:0.#} %, faltas de {columna.Maximo:0})"
                                    : columna.Maximo is decimal m
                                        ? $"({columna.Ponderacion:0.#} %, de {m:0.##})"
                                        : $"({columna.Ponderacion:0.#} %)")
                                .FontSize(7)
                                .NormalWeight();
                        });
                    }

                    h.Cell().Element(Titulo).AlignBottom().AlignRight().Text("Promedio");
                });

                for (int i = 0; i < alumnos.Count; i++)
                {
                    var a = alumnos[i];
                    tabla.Cell().Element(Celda).Text((i + 1).ToString());
                    tabla.Cell().Element(Celda).Text(a.Alumno.Id.ToString());
                    tabla.Cell().Element(Celda).Text(t => { t.ClampLines(1, "…"); t.Span(a.Alumno.Nombre); });

                    foreach (decimal? valor in a.Calificaciones)
                        tabla.Cell().Element(Celda).AlignCenter().Text(valor is decimal v ? $"{v:0.##}" : "");

                    tabla.Cell().Element(Celda).AlignRight().Text(t =>
                    {
                        if (a.Alumno.Promedio is not decimal p)
                            return;

                        var texto = t.Span($"{p:0.0}{(a.Alumno.PromedioCompleto ? "" : "*")}").Bold();
                        if (p < ServicioEvaluaciones.Minima)
                            texto.FontColor(Colors.Red.Darken2);   // reprobado
                    });
                }
            });
        }

        private static void Totales(IContainer contenedor, GrupoCalificado g)
        {
            var alumnos = g.Datos.Alumnos;

            contenedor.PaddingTop(6).Row(fila =>
            {
                fila.RelativeItem().Text(t =>
                {
                    if (alumnos.Any(a => a.Alumno.Promedio is not null && !a.Alumno.PromedioCompleto))
                        t.Span("* Promedio parcial: le faltan calificaciones.   ").FontSize(8);

                    //t.Span($"En rojo: promedio menor a {ServicioEvaluaciones.Minima:0}.").FontSize(8);
                });

                fila.ConstantItem(260).AlignRight().Text(t =>
                {
                    t.Span($"{alumnos.Count} {(alumnos.Count == 1 ? "alumno" : "alumnos")}").Bold();
                    t.Span($"  ·  Aprobados: {g.Aprobados}  ·  Reprobados: {g.Reprobados}");
                });
            });
        }

        // ---------- Por grupo ----------

        private void Resumen(IContainer contenedor)
        {
            contenedor.Column(col =>
            {
                col.Item().Table(tabla =>
                {
                    tabla.ColumnsDefinition(c =>
                    {
                        c.ConstantColumn(62);    // Grupo
                        c.RelativeColumn(3);     // Nombre
                        c.RelativeColumn(4);     // Maestro
                        c.ConstantColumn(72);    // Horario
                        c.ConstantColumn(52);    // Alumnos
                        c.ConstantColumn(50);    // Promedio
                        c.ConstantColumn(50);    // Aprobados
                        c.ConstantColumn(54);    // Reprobados
                    });

                    tabla.Header(h =>
                    {
                        h.Cell().Element(Titulo).Text("Grupo");
                        h.Cell().Element(Titulo).Text("Nombre");
                        h.Cell().Element(Titulo).Text("Maestro");
                        h.Cell().Element(Titulo).Text("Horario");
                        h.Cell().Element(Titulo).AlignRight().Text("Alumnos");
                        h.Cell().Element(Titulo).AlignRight().Text("Prom.");
                        h.Cell().Element(Titulo).AlignRight().Text("Aprob.");
                        h.Cell().Element(Titulo).AlignRight().Text("Reprob.");
                    });

                    foreach (var g in _grupos)
                    {
                        tabla.Cell().Element(Celda).Text(g.Curso);
                        tabla.Cell().Element(Celda).Text(t => { t.ClampLines(1, "…"); t.Span(g.Grupo.Codigo > 0 ? g.Grupo.Nombre : g.Grupo.Nivel); });
                        tabla.Cell().Element(Celda).Text(t => { t.ClampLines(1, "…"); t.Span(g.Grupo.Maestro.ToUpperInvariant()); });
                        tabla.Cell().Element(Celda).Text(t => { t.ClampLines(1, "…"); t.Span(g.Grupo.Horario); });
                        tabla.Cell().Element(Celda).AlignRight().Text(g.Datos.Alumnos.Count.ToString());
                        tabla.Cell().Element(Celda).AlignRight().Text(t =>
                        {
                            if (g.Promedio is not decimal p)
                                return;

                            var texto = t.Span($"{p:0.0}").Bold();
                            if (p < ServicioEvaluaciones.Minima)
                                texto.FontColor(Colors.Red.Darken2);
                        });
                        tabla.Cell().Element(Celda).AlignRight().Text(g.Aprobados.ToString());
                        tabla.Cell().Element(Celda).AlignRight().Text(g.Reprobados.ToString());
                    }
                });

                var todos = _grupos.SelectMany(g => g.Promedios).ToList();
                int alumnos = _grupos.Sum(g => g.Datos.Alumnos.Count);

                col.Item().PaddingTop(8).Row(fila =>
                {
                    //fila.RelativeItem().Text($"En rojo: promedio menor a {ServicioEvaluaciones.Minima:0}.").FontSize(8);

                    fila.ConstantItem(360).AlignRight().Text(t =>
                    {
                        t.Span($"{_grupos.Count} {(_grupos.Count == 1 ? "grupo" : "grupos")} · {alumnos} {(alumnos == 1 ? "alumno" : "alumnos")}");

                        if (todos.Count > 0)
                        {
                            decimal general = Math.Round(todos.Average(), 1, MidpointRounding.AwayFromZero);
                            int aprobados = todos.Count(p => p >= ServicioEvaluaciones.Minima);
                            t.Span($"  ·  Promedio general: {general:0.0}").Bold();
                            t.Span($"  ·  Aprobados: {aprobados} de {todos.Count}");
                        }
                    });
                });
            });
        }

        // ---------- Auxiliares ----------

        private static IContainer Titulo(IContainer c) => c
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
