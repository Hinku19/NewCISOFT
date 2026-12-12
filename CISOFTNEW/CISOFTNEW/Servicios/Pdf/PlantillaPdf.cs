using System.Globalization;
using System.Reflection;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace CISOFTNEW.Servicios.Pdf
{
    /// <summary>
    /// Piezas comunes de los reportes PDF (QuestPDF): datos de la empresa, logotipo,
    /// encabezado con título y pie con "Página X de Y" y la fecha.
    /// Los reportes nuevos (boleta, ficha de alumnos...) deben armarse con estas piezas.
    /// </summary>
    public static class PlantillaPdf
    {
        public const string Empresa = "VISION XXI STG S.A. DE C.V.";

        public const string Departamento = "CENTRO DE INGLÉS";

        /// <summary>Fuente de todos los reportes (la de Windows; ver <see cref="Configurar"/>).</summary>
        public const string Fuente = "Arial";

        public static readonly CultureInfo Espanol = CultureInfo.GetCultureInfo("es-MX");

        private static readonly Lazy<byte[]> _logo = new(() =>
        {
            // Recurso incrustado en el .csproj (Resources\socoadalogo.png)
            using Stream? s = Assembly.GetExecutingAssembly().GetManifestResourceStream("CISOFTNEW.socoadalogo.png");
            if (s is null)
                throw new InvalidOperationException("No se encontró el logotipo CISOFTNEW.socoadalogo.png incrustado en el ensamblado.");

            using var ms = new MemoryStream();
            s.CopyTo(ms);
            return ms.ToArray();
        });

        public static byte[] Logo => _logo.Value;

        private static bool _configurado;

        /// <summary>
        /// Licencia y fuentes de QuestPDF. Se llama antes de generar cualquier PDF.
        /// La app solo corre en Windows, así que se usan las fuentes instaladas (Arial).
        /// </summary>
        public static void Configurar()
        {
            if (_configurado)
                return;

            QuestPDF.Settings.License = LicenseType.Community;
            QuestPDF.Settings.UseSystemFonts = true;
            RegistrarAngosta();
            _configurado = true;
        }

        /// <summary>
        /// Letra angosta para las tablas con muchas columnas: Arial Narrow si está instalada (viene con
        /// Office), si no, Arial. Se fija en <see cref="Configurar"/>.
        /// </summary>
        public static string FuenteAngosta { get; private set; } = Fuente;

        // Windows la instala como parte de la familia "Arial" (ancho condensado), y QuestPDF no elige por
        // ancho: se registra con su propio nombre desde el archivo.
        private static void RegistrarAngosta()
        {
            string carpeta = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);
            string normal = Path.Combine(carpeta, "ARIALN.TTF");
            string negrita = Path.Combine(carpeta, "ARIALNB.TTF");

            if (!File.Exists(normal))
                return;

            try
            {
                using (var f = File.OpenRead(normal))
                    QuestPDF.Drawing.FontManager.RegisterFontWithCustomName("Arial Narrow", f);

                if (File.Exists(negrita))
                    using (var f = File.OpenRead(negrita))
                        QuestPDF.Drawing.FontManager.RegisterFontWithCustomName("Arial Narrow", f);

                FuenteAngosta = "Arial Narrow";
            }
            catch
            {
                // Si no se puede leer, se queda Arial
            }
        }

        /// <summary>"martes, 17 de abril de 2012".</summary>
        public static string FechaLarga(DateTime fecha) =>
            fecha.ToString("dddd, d 'de' MMMM 'de' yyyy", Espanol);

        /// <summary>"09:00:00 a. m." (como en los reportes del sistema anterior); "" si no hay hora.</summary>
        public static string Hora(DateTime? hora) => hora is DateTime h
            ? $"{h.ToString("hh:mm:ss", CultureInfo.InvariantCulture)} {(h.Hour < 12 ? "a. m." : "p. m.")}"
            : "";

        /// <summary>
        /// Logotipo a la izquierda; título, empresa y departamento centrados en la hoja;
        /// a la derecha, abajo, lo que mande el reporte (por ejemplo "ETAPA: 202608");
        /// y centrado debajo del departamento, otra línea opcional (por ejemplo "Curso: 202610").
        /// </summary>
        public static void Encabezado(IContainer contenedor, string titulo, Action<IContainer>? derecha = null, Action<IContainer>? debajo = null)
        {
            const float lateral = 130;   // igual en los dos lados para que el título quede centrado en la hoja

            contenedor.Row(fila =>
            {
                fila.ConstantItem(lateral)
                    .AlignLeft()
                    .Height(70)
                    .Image(Logo)
                    .FitArea();

                fila.RelativeItem().Column(col =>
                {
                    col.Item().AlignCenter().Text(titulo).FontSize(14).Bold();
                    col.Item().PaddingTop(4).AlignCenter().Text(Empresa).FontSize(10);
                    col.Item().PaddingTop(4).AlignCenter().Text(Departamento).FontSize(10);

                    if (debajo is not null)
                        debajo(col.Item().PaddingTop(4).AlignCenter());
                });

                var lado = fila.ConstantItem(lateral).AlignBottom().AlignRight();
                if (derecha is not null)
                    derecha(lado);
            });
        }

        /// <summary>Línea, "Página X de Y" al centro y la fecha de hoy a la derecha.</summary>
        public static void Pie(IContainer contenedor, DateTime generado)
        {
            contenedor.Column(col =>
            {
                col.Item().LineHorizontal(1).LineColor(Colors.Black);

                col.Item().PaddingTop(6).Row(fila =>
                {
                    fila.RelativeItem(5);

                    fila.RelativeItem(3).AlignCenter().Text(t =>
                    {
                        t.Span("Página ");
                        t.CurrentPageNumber();
                        t.Span(" de ");
                        t.TotalPages();
                    });

                    fila.RelativeItem(5).PaddingLeft(30).Text(FechaLarga(generado));
                });
            });
        }
    }
}
