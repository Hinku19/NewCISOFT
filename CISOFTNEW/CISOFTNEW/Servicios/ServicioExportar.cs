// using System.Collections;
// using System.Diagnostics;
// using System.Text;

// namespace CISOFTNEW.Servicios
// {
//   //  <summary>Guarda un reporte como CSV (se va a abrir en excel) en Documents/CISoft Reportes.</summary>

//   public class ServicioExportar
//     {
//         //TODO: armar el contenido del archivo CSV en memoria (convierte los encabezados y las filas del reporte en texto, separados por comas)
//         public string GuardarCSV(string nombre, IEnumerable<string> encabezados, IEnumerable<IEnumerable<object?>> filas)
//         {
//             //Acumulador de texto, se usa StringBuilder porque es mas rápido al contar renglones excel
//             var sb = new StringBuilder();
//             sb.AppendLine(string.Join(",", encabezados.Select(Celda)));//empieza la construcción del CSV
//             foreach (var fila in filas)
//                 sb.AppendLine(string.Join(",", fila.Select(Celda)));//Queda así: Matricula,Nombre,Grupo,Tipo,Celular

//             string carpeta = Path.Combine(
//                 Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "CISoft Reportes");
//                 Directory.CreateDirectory(carpeta);

//             string ruta = Path.Combine(carpeta, $"{nombre} {DateTime.Now:yyyy-MM-dd HHmm}.csv");
//             File.WriteAllText(ruta, sb.ToString(), new UTF8Encoding(true));

//             Process.Start(new ProcessStartInfo(ruta) { UseShellExecute = true});
//             return ruta
            
//         }

//         //pone entre comillas lo que traiga comas, comillas o saltos de línea dentro de excel
//         private static string Celda(object? valor)
//         {
//             string s =  Convert.ToString(valor) ?? "";
//             return s.IndexOfAny(new[]{',',' '"', '\n', '\r'}) >=0
//                 ? $"\"{s.Replace("\"", "\"\"")}\""
//                 : s;
//         }
//     }
// }