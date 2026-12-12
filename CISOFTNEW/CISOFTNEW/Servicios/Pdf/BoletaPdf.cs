using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace CISOFTNEW.Servicios.Pdf
{
    /// <summary>
    /// Boleta de calificaciones de un alumno en un grupo evaluado: cada rubro con su ponderación, lo
    /// capturado, el porcentaje y los puntos que aporta al promedio. Es el filtro "Un alumno" del
    /// reporte de Calificaciones. Usa el encabezado y el pie de los demás reportes (<see cref="PlantillaPdf"/>).
    /// </summary>
    public class BoletaPdf : IDocument
    {
        private readonly string _etapa;
        private readonly Grupo _grupo;
        private readonly List<ColumnaEvaluacion> _columnas;
        private readonly AlumnoCalificado _alumno;
        private readonly DateTime _generado;

        public BoletaPdf(string etapa, Grupo grupo, List<ColumnaEvaluacion> columnas, AlumnoCalificado alumno, DateTime generado)
        {
            _etapa = etapa;
            _grupo = grupo;
            _columnas = columnas;
            _alumno = alumno;
            _generado = generado;
        }

        private string Curso => _grupo.Codigo > 0 ? _grupo.Codigo.ToString() : _grupo.Nombre;

        public DocumentMetadata GetMetadata() => new()
        {
            Title = $"Boleta {_alumno.Alumno.Nombre} {_etapa}",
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
                pagina.DefaultTextStyle(t => t.FontFamily(PlantillaPdf.Fuente).FontSize(10));

                pagina.Header().PaddingBottom(10).Element(c => PlantillaPdf.Encabezado(c, "BOLETA DE CALIFICACIONES", derecha => derecha
                    .Text(t =>
                    {
                        t.Span("ETAPA:  ").FontSize(11).Bold();
                        t.Span(_etapa).FontSize(13);
                    })));

                pagina.Content().Column(col =>
                {
                    col.Item().Element(Datos);
                    col.Item().PaddingTop(12).Element(Rubros);
                    col.Item().PaddingTop(10).Element(Resultado);
                });

                pagina.Footer().Element(c => PlantillaPdf.Pie(c, _generado));
            });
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
                        fila.ConstantItem(150).Element(c => Campo(c, "Matrícula:", _alumno.Alumno.Id.ToString()));
                        fila.RelativeItem().Element(c => Campo(c, "Alumno:", _alumno.Alumno.Nombre));
                    });

                    col.Item().Row(fila =>
                    {
                        fila.RelativeItem(3).Element(c => Campo(c, "Grupo:", $"{Curso}  {(_grupo.Codigo > 0 ? _grupo.Nombre : "")}".Trim()));
                        fila.RelativeItem(2).Element(c => Campo(c, "Nivel:", _grupo.Nivel));
                    });

                    col.Item().Row(fila =>
                    {
                        fila.RelativeItem(3).Element(c => Campo(c, "Maestro:", _grupo.Maestro.ToUpperInvariant()));
                        fila.RelativeItem(2).Element(c => Campo(c, "Horario:", Horario(_grupo)));
                    });
                });
        }

        private void Rubros(IContainer contenedor)
        {
            contenedor.Table(tabla =>
            {
                tabla.ColumnsDefinition(c =>
                {
                    c.RelativeColumn(4);     // Rubro
                    c.ConstantColumn(80);    // Ponderación
                    c.ConstantColumn(110);   // Capturado
                    c.ConstantColumn(80);    // Porcentaje
                    c.ConstantColumn(80);    // Puntos
                });

                tabla.Header(h =>
                {
                    h.Cell().Element(Titulo).Text("Rubro");
                    h.Cell().Element(Titulo).AlignRight().Text("Ponderación");
                    h.Cell().Element(Titulo).AlignCenter().Text("Calificación");
                    h.Cell().Element(Titulo).AlignRight().Text("Porcentaje");
                    h.Cell().Element(Titulo).AlignRight().Text("Puntos");
                });

                for (int i = 0; i < _columnas.Count; i++)
                {
                    var columna = _columnas[i];
                    decimal? valor = i < _alumno.Calificaciones.Count ? _alumno.Calificaciones[i] : null;
                    decimal? porcentaje = valor is decimal v ? Math.Max(0, Math.Min(100, columna.Porcentaje(v))) : null;

                    tabla.Cell().Element(Celda).Text(columna.Nombre);
                    tabla.Cell().Element(Celda).AlignRight().Text($"{columna.Ponderacion:0.##} %");
                    tabla.Cell().Element(Celda).AlignCenter().Text(Capturado(columna, valor));
                    tabla.Cell().Element(Celda).AlignRight().Text(porcentaje is decimal p ? $"{p:0.#} %" : "—");
                    tabla.Cell().Element(Celda).AlignRight().Text(porcentaje is decimal q ? $"{q * columna.Ponderacion / 100:0.##}" : "—");
                }
            });
        }

        private void Resultado(IContainer contenedor)
        {
            var a = _alumno.Alumno;

            contenedor.Row(fila =>
            {
                fila.RelativeItem().Text(t =>
                {
                    if (a.Promedio is not null && !a.PromedioCompleto)
                        t.Line("* Promedio parcial: le faltan calificaciones (se calcula con los rubros capturados).").FontSize(8);

                    t.Span($"Calificación mínima aprobatoria: {ServicioEvaluaciones.Minima:0}.").FontSize(8);
                });

                fila.ConstantItem(230).Border(1).BorderColor(Colors.Black).Padding(6).AlignRight().Text(t =>
                {
                    t.Span("PROMEDIO:  ").FontSize(11).Bold();

                    if (a.Promedio is not decimal p)
                    {
                        t.Span("—").FontSize(14).Bold();
                        return;
                    }

                    var promedio = t.Span($"{p:0.0}{(a.PromedioCompleto ? "" : "*")}").FontSize(14).Bold();
                    bool aprobado = p >= ServicioEvaluaciones.Minima;
                    if (!aprobado)
                        promedio.FontColor(Colors.Red.Darken2);

                    t.Span(aprobado ? "   APROBADO" : "   REPROBADO").FontSize(10).Bold();
                });
            });
        }

        /// <summary>Lo capturado tal como lo ve el maestro: "4 de 7", "2 faltas de 40", "95".</summary>
        private static string Capturado(ColumnaEvaluacion columna, decimal? valor)
        {
            if (valor is not decimal v)
                return "Sin calificar";

            if (columna.EsAsistencia)
                return $"{v:0} {(v == 1 ? "falta" : "faltas")} de {columna.Maximo:0} días";

            return columna.Maximo is decimal m ? $"{v:0.##} de {m:0.##}" : $"{v:0.##}";
        }

        private static IContainer Titulo(IContainer c) => c
            .BorderBottom(1)
            .BorderColor(Colors.Black)
            .PaddingVertical(4)
            .PaddingHorizontal(4)
            .DefaultTextStyle(t => t.FontSize(10).Bold());

        private static IContainer Celda(IContainer c) => c
            .BorderBottom(0.5f)
            .BorderColor(Colors.Grey.Lighten1)
            .PaddingVertical(5)
            .PaddingHorizontal(4);

        private static string Horario(Grupo g) =>
            g.HoraInicio is null
                ? ""
                : g.HoraFin is null
                    ? PlantillaPdf.Hora(g.HoraInicio)
                    : $"{PlantillaPdf.Hora(g.HoraInicio)} a {PlantillaPdf.Hora(g.HoraFin)}";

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
