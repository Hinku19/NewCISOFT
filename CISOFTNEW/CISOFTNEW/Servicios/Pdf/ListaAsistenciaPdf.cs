using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace CISOFTNEW.Servicios.Pdf
{
    /// <summary>
    /// Reporte "Lista de asistencia" (como la del sistema anterior): cada grupo en su hoja horizontal,
    /// con los datos del curso y la etapa, y una cuadrícula en blanco de 4 semanas (lunes a viernes)
    /// más la columna del examen para llenarla a mano. Abajo, la clave de las marcas.
    /// Usa el encabezado y el pie de los demás reportes (<see cref="PlantillaPdf"/>).
    /// </summary>
    public class ListaAsistenciaPdf : IDocument
    {
        private const int Semanas = 4;

        private static readonly string[] Dias = { "Lun", "Mar", "Mié", "Jue", "Vie" };

        /// <summary>Clave de las marcas que se anotan en la lista.</summary>
        private static readonly (string Significado, string Marca)[] Clave =
        {
            // En inglés, como en la lista del sistema anterior
            ("Attendance", "*"),
            ("Tardy", "T"),
            ("Absence", "/"),
            ("Escuse", "E"),
            ("Student Ban", "--"),
            ("Late Registration", "R"),
            ("Free Absence", "X")
        };

        private readonly PeriodoEscolar _etapa;
        private readonly IReadOnlyList<GrupoConAlumnos> _grupos;
        private readonly DateTime _generado;

        public ListaAsistenciaPdf(PeriodoEscolar etapa, IReadOnlyList<GrupoConAlumnos> grupos, DateTime generado)
        {
            _etapa = etapa;
            _grupos = grupos;
            _generado = generado;
        }

        private string Etapa => _etapa.Codigo ?? "";

        public DocumentMetadata GetMetadata() => new()
        {
            Title = $"Lista de asistencia {Etapa}",
            Author = PlantillaPdf.Empresa,
            CreationDate = _generado
        };

        public void Compose(IDocumentContainer documento)
        {
            documento.Page(pagina =>
            {
                pagina.Size(PageSizes.Letter.Landscape());
                pagina.MarginTop(20);
                pagina.MarginBottom(24);
                pagina.MarginHorizontal(20);
                pagina.DefaultTextStyle(t => t.FontFamily(PlantillaPdf.Fuente).FontSize(8));

                pagina.Header().Element(Encabezado);
                pagina.Content().Element(Contenido);
                pagina.Footer().Element(Pie);
            });
        }

        private void Encabezado(IContainer contenedor)
        {
            contenedor.PaddingBottom(8).Element(c => PlantillaPdf.Encabezado(c, "LISTA DE ASISTENCIA", derecha => derecha
                .Text(t =>
                {
                    t.Span("ETAPA:  ").FontSize(11).Bold();
                    t.Span(Etapa).FontSize(13);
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
                    col.Item().Element(c => DatosCurso(c, grupo));
                    col.Item().PaddingTop(6).Element(c => Lista(c, grupo.Alumnos));
                }
            });
        }

        private void DatosCurso(IContainer contenedor, GrupoConAlumnos g)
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
                        fila.RelativeItem(4).Element(c => Campo(c, "Curso:", g.Curso));
                        fila.RelativeItem(3).Element(c => Campo(c, "Nivel:", g.Grupo.Nivel));
                        fila.RelativeItem(3).Element(c => Campo(c, "Horario:", Horario(g.Grupo)));
                        fila.RelativeItem(3).Element(c => Campo(c, "Etapa:", Etapa));
                    });

                    col.Item().Row(fila =>
                    {
                        fila.RelativeItem(4).Element(c => Campo(c, "Nombre curso:", g.Grupo.Nombre));
                        fila.RelativeItem(3).Element(c => Campo(c, "Inicio curso:", Fecha(_etapa.FechaInicio)));
                        fila.RelativeItem(3).Element(c => Campo(c, "Salón:", g.Grupo.Salon));
                        fila.RelativeItem(3).Element(c => Campo(c, "Nombre etapa:", _etapa.Descripcion));
                    });

                    col.Item().Row(fila =>
                    {
                        fila.RelativeItem(4).Element(c => Campo(c, "Profesor:", g.Grupo.Maestro.ToUpperInvariant()));
                        fila.RelativeItem(3).Element(c => Campo(c, "Fin curso:", Fecha(_etapa.FechaFin)));
                        fila.RelativeItem(6);
                    });
                });
        }

        private static void Lista(IContainer contenedor, List<AlumnoDelGrupo> alumnos)
        {
            contenedor.Table(tabla =>
            {
                tabla.ColumnsDefinition(c =>
                {
                    c.ConstantColumn(22);    // No.
                    c.ConstantColumn(54);    // Matrícula
                    c.RelativeColumn();      // Nombre
                    for (int i = 0; i < Semanas * Dias.Length; i++)
                        c.ConstantColumn(22);
                    c.ConstantColumn(25);    // Examen
                });

                // Se repite en cada hoja si la lista no cabe en una
                tabla.Header(h =>
                {
                    h.Cell().Element(Titulo).Text("No.");
                    h.Cell().Element(Titulo).Text("Matrícula");
                    h.Cell().Element(Titulo).Text("Nombre");

                    for (int s = 0; s < Semanas; s++)
                        foreach (string dia in Dias)
                            h.Cell().Element(Casilla).Element(Titulo).AlignCenter().Text(dia).FontSize(7);

                    h.Cell().Element(Casilla).Element(Titulo).AlignCenter().Text("Exa").FontSize(7);
                });

                for (int i = 0; i < alumnos.Count; i++)
                {
                    var a = alumnos[i];
                    tabla.Cell().Element(Celda).Text((i + 1).ToString());
                    tabla.Cell().Element(Celda).Text(a.Id.ToString());
                    tabla.Cell().Element(Celda).Text(t => { t.ClampLines(1, "…"); t.Span(a.Nombre.ToUpperInvariant()); });

                    for (int d = 0; d <= Semanas * Dias.Length; d++)
                        tabla.Cell().Element(Casilla).Element(Celda);
                }
            });

            static IContainer Titulo(IContainer c) => c
                .BorderBottom(1)
                .BorderTop(1)
                .BorderColor(Colors.Black)
                .PaddingVertical(3)
                .PaddingHorizontal(2)
                .DefaultTextStyle(t => t.FontSize(8).Bold());

            static IContainer Celda(IContainer c) => c
                .BorderBottom(0.5f)
                .BorderColor(Colors.Black)
                .MinHeight(15)
                .PaddingVertical(3)
                .PaddingHorizontal(2);

            // Línea a la izquierda de cada casilla de día (las verticales de la cuadrícula)
            static IContainer Casilla(IContainer c) => c
                .BorderLeft(0.5f)
                .BorderColor(Colors.Black);
        }

        private void Pie(IContainer contenedor)
        {
            contenedor.Column(col =>
            {
                col.Item().LineHorizontal(1).LineColor(Colors.Black);

                col.Item().PaddingVertical(4).Row(fila =>
                {
                    foreach (var (significado, marca) in Clave)
                    {
                        fila.RelativeItem().AlignCenter().Text(t =>
                        {
                            t.Span(significado + ":  ").Bold();
                            t.Span(marca).Bold();
                        });
                    }
                });

                col.Item().Element(c => PlantillaPdf.Pie(c, _generado));
            });
        }

        private static string Horario(Grupo g) =>
            g.HoraInicio is null
                ? ""
                : g.HoraFin is null
                    ? PlantillaPdf.Hora(g.HoraInicio)
                    : $"{PlantillaPdf.Hora(g.HoraInicio)} a {PlantillaPdf.Hora(g.HoraFin)}";

        private static string Fecha(DateTime? fecha) => fecha is DateTime f ? $"{f:dd/MM/yyyy}" : "";

        /// <summary>Etiqueta en negritas y el valor junto; lo que no cabe en un renglón se recorta.</summary>
        private static void Campo(IContainer contenedor, string etiqueta, string? valor)
        {
            contenedor.PaddingRight(4).Text(t =>
            {
                t.ClampLines(1, "");
                t.Span(etiqueta + " ").FontSize(9).Bold();
                t.Span(valor ?? "").FontSize(9);
            });
        }
    }
}
