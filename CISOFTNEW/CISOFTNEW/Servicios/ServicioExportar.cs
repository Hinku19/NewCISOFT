using System.Collections;
using System.Diagnostics;
using System.Text;
using CISOFTNEW.Servicios.Pdf;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;

namespace CISOFTNEW.Servicios
{
  //  <summary>Guarda un reporte como CSV (se va a abrir en excel) en Documents/ECSoft Reportes.</summary>

  public class ServicioExportar
    {
        //TODO: armar el contenido del archivo CSV en memoria (convierte los encabezados y las filas del reporte en texto, separados por comas)
        public string GuardarCSV(string nombre, IEnumerable<string> encabezados, IEnumerable<IEnumerable<object?>> filas)
        {
            //Acumulador de texto, se usa StringBuilder porque es mas rápido al contar renglones excel
            var sb = new StringBuilder();
            sb.AppendLine(string.Join(",", encabezados.Select(Celda)));//empieza la construcción del CSV
            foreach (var fila in filas)
                sb.AppendLine(string.Join(",", fila.Select(Celda)));//Queda así: Matricula,Nombre,Grupo,Tipo,Celular

            string ruta = RutaNueva(nombre, "csv");
            File.WriteAllText(ruta, sb.ToString(), new UTF8Encoding(true));

            Process.Start(new ProcessStartInfo(ruta) { UseShellExecute = true});
            return ruta;

        }

        //genera un reporte PDF hecho con QuestPDF (Servicios/Pdf), lo guarda en la misma carpeta y lo abre
        public string GuardarPDF(string nombre, IDocument documento)
        {
            PlantillaPdf.Configurar();

            string ruta = RutaNueva(nombre, "pdf");
            documento.GeneratePdf(ruta);

            Process.Start(new ProcessStartInfo(ruta) { UseShellExecute = true });
            return ruta;
        }

        //Documents/ECSoft Reportes/<nombre> 2026-12-02 1530.<extension>
        private static string RutaNueva(string nombre, string extension)
        {
            string carpeta = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "ECSoft Reportes");
            Directory.CreateDirectory(carpeta);

            // Un nombre de grupo o de alumno con "/" o ":" no debe romper la ruta
            foreach (char c in Path.GetInvalidFileNameChars())
                nombre = nombre.Replace(c, '-');

            return Path.Combine(carpeta, $"{nombre} {DateTime.Now:yyyy-MM-dd HHmm}.{extension}");
        }

        //pone entre comillas lo que traiga comas, comillas o saltos de línea dentro de excel
        private static string Celda(object? valor)
        {
            string s =  Convert.ToString(valor) ?? "";
            return s.IndexOfAny(new[] { ',', '"', '\n', '\r' }) >=0
                ? $"\"{s.Replace("\"", "\"\"")}\""
                : s;
        }
    }
}