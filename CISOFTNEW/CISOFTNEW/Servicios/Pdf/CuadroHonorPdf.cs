using System.Globalization;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace CISOFTNEW.Servicios.Pdf
{
    /// <summary>Hoja del cuadro de honor.</summary>
    public enum CategoriaHonor
    {
        /// <summary>Asistencia y calificación perfectas.</summary>
        AsistenciaYCalificacion,

        /// <summary>Solo asistencia perfecta (sin calificación perfecta).</summary>
        Asistencia
    }

    /// <summary>
    /// Hoja "PERFECT Attendance / Attendance &amp; Score" para pegar en el cuadro de honor
    /// (inspo: Desktop/MS/perfect_*.pdf): título grande y la lista numerada de nombres en columnas,
    /// alfabética por apellido, con el nombre primero ("Santiago Alain Arellanes Araiza").
    /// Las categorías son excluyentes: quien tiene las dos solo sale en "Attendance &amp; Score".
    /// </summary>
    public class CuadroHonorPdf : IDocument
    {
        private const string Rojo = "#E3261F";
        private const string Azul = "#1C3F94";
        // Segoe UI viene con Windows; el título usa su peso Black (seguibl.ttf / seguibli.ttf)
        private const string FuenteTitulo = "Segoe UI";
        private const string FuenteNombres = "Segoe UI";

        // Acomodo según cuántos nombres hay: hasta 42 como en el ejemplo; con más, letra un poco más chica
        // y más renglones (y otra hoja si no caben). Siempre 2 columnas: con 3 los nombres no caben.
        private record Acomodo(int Columnas, int Renglones, float Letra, float Alto, float Margen);

        private static readonly Acomodo DosColumnas = new(2, 21, 13, 26, 60);
        private static readonly Acomodo Apretado = new(2, 27, 11, 19.5f, 50);

        private readonly CategoriaHonor _categoria;
        private readonly IReadOnlyList<string> _nombres;
        private readonly DateTime _generado;

        /// <param name="nombres">Ya ordenados y con el formato final (ver <see cref="NombreParaHonor"/>).</param>
        public CuadroHonorPdf(CategoriaHonor categoria, IReadOnlyList<string> nombres, DateTime generado)
        {
            _categoria = categoria;
            _nombres = nombres;
            _generado = generado;
        }

        public static string NombreArchivo(CategoriaHonor c) => c switch
        {
            CategoriaHonor.Asistencia => "Perfect Attendance",
            _ => "Perfect Attendance & Score"
        };

        public DocumentMetadata GetMetadata() => new()
        {
            Title = NombreArchivo(_categoria),
            Author = PlantillaPdf.Empresa,
            CreationDate = _generado
        };

        public void Compose(IDocumentContainer documento)
        {
            var acomodo = _nombres.Count <= DosColumnas.Columnas * DosColumnas.Renglones ? DosColumnas : Apretado;
            int porHoja = acomodo.Columnas * acomodo.Renglones;

            for (int inicio = 0; inicio == 0 || inicio < _nombres.Count; inicio += porHoja)
            {
                int desde = inicio;
                var hoja = _nombres.Skip(desde).Take(porHoja).ToList();

                documento.Page(pagina =>
                {
                    pagina.Size(PageSizes.Letter);
                    pagina.MarginVertical(54);
                    pagina.MarginHorizontal(acomodo.Margen);
                    pagina.DefaultTextStyle(t => t.FontFamily(FuenteNombres).FontSize(acomodo.Letra).Bold().FontColor(Colors.Black));

                    pagina.Content().Column(col =>
                    {
                        col.Item().Element(Titulo);
                        col.Item().PaddingTop(18).Element(c => Lista(c, hoja, desde, acomodo, _nombres.Count));
                    });
                });
            }
        }

        private void Titulo(IContainer contenedor)
        {
            contenedor.AlignCenter().Column(col =>
            {
                col.Item().AlignCenter().Text("PERFECT")
                    .FontFamily(FuenteTitulo).Black().FontSize(78).FontColor(Rojo).LineHeight(0.9f);

                col.Item().AlignCenter().Text(t =>
                {
                    t.DefaultTextStyle(s => s.FontFamily(FuenteTitulo).Black().FontSize(44).Italic().FontColor(Azul).LineHeight(0.9f));

                    switch (_categoria)
                    {
                        case CategoriaHonor.Asistencia:
                            t.Span("Attendance");
                            break;
                        default:
                            t.Span("Attendance ");
                            t.Span("&").FontColor(Rojo);
                            t.Span(" Score");
                            break;
                    }
                });
            });
        }

        /// <summary>Nombres numerados, llenando cada columna de arriba hacia abajo y repartidos parejo.</summary>
        private static void Lista(IContainer contenedor, List<string> nombres, int desde, Acomodo a, int total)
        {
            if (nombres.Count == 0)
            {
                contenedor.AlignCenter().PaddingTop(40).Text("Ningún alumno en esta categoría.").FontColor(Colors.Grey.Darken1);
                return;
            }

            int porColumna = (int)Math.Ceiling(nombres.Count / (double)a.Columnas);
            // Ancho del número más grande ("38." o "100.")
            float numero = a.Letra * (0.6f * (total.ToString().Length + 1) + 0.3f);

            contenedor.Row(fila =>
            {
                fila.Spacing(14);

                for (int c = 0; c < a.Columnas; c++)
                {
                    var columna = nombres.Skip(c * porColumna).Take(porColumna).ToList();
                    int primero = desde + c * porColumna;

                    fila.RelativeItem().Column(col =>
                    {
                        for (int i = 0; i < columna.Count; i++)
                        {
                            int n = primero + i + 1;
                            string nombre = columna[i];

                            // Un nombre largo se achica para caber en un renglón en lugar de partirse
                            col.Item().Height(a.Alto).AlignMiddle().Row(r =>
                            {
                                r.ConstantItem(numero).AlignMiddle().Text($"{n}.");
                                r.RelativeItem().AlignMiddle().ScaleToFit().Text(nombre);
                            });
                        }
                    });
                }
            });
        }

        private static readonly HashSet<string> Particulas = new() { "de", "del", "la", "las", "los", "y", "van", "von", "da", "di" };

        /// <summary>
        /// "SANTIAGO ALAIN" + "ARELLANES ARAIZA" → "Santiago Alain Arellanes Araiza".
        /// Sin las partes, usa el nombre completo tal como viene (apellidos primero).
        /// "DE LA CRUZ" → "de la Cruz" (las partículas en minúscula, salvo al inicio).
        /// </summary>
        public static string NombreParaHonor(AlumnoDelGrupo a)
        {
            string completo = a.Nombres is not null
                ? $"{a.Nombres} {a.Apellidos}"
                : a.Nombre;

            var palabras = completo.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var ti = PlantillaPdf.Espanol.TextInfo;

            return string.Join(" ", palabras.Select((p, i) =>
            {
                string min = p.ToLower(PlantillaPdf.Espanol);
                if (i > 0 && Particulas.Contains(min))
                    return min;

                // "MARIA-JOSE" → "Maria-Jose"
                return string.Join("-", min.Split('-').Select(s => s.Length == 0 ? s : ti.ToUpper(s[0]) + s[1..]));
            }));
        }

        /// <summary>Orden del cuadro de honor: por apellidos y luego nombres.</summary>
        public static string ClaveOrden(AlumnoDelGrupo a) =>
            (a.Apellidos is not null ? $"{a.Apellidos} {a.Nombres}" : a.Nombre).ToUpper(CultureInfo.InvariantCulture);
    }
}
