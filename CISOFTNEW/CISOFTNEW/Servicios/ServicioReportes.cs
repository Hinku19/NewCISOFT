using System.Globalization;
using System.Text;

namespace CISOFTNEW.Servicios
{
    /// <summary>Un reporte que se puede elegir en la pantalla de Reportes.</summary>
    /// <param name="Icono">Código hexadecimal de Segoe MDL2 Assets, por ejemplo "E716".</param>
    /// <param name="Ruta">Pantalla Blazor del reporte, por ejemplo "reportes/alumnos-activos";
    /// null = todavía no está hecho (se muestra "En construcción").</param>
    public record Reporte(string Id, string Nombre, string Descripcion, string Categoria, string Icono, string? Ruta)
    {
        public bool Disponible => Ruta is not null;
    }

    /// <summary>
    /// Catálogo de reportes de la pantalla Pantallas/Reportes.razor.
    /// Para agregar un reporte basta con agregar una línea a <see cref="_reportes"/>; cuando su pantalla
    /// exista, se le pone la ruta.
    /// </summary>
    public class ServicioReportes
    {
        private static readonly List<Reporte> _reportes = new()
        {
            new Reporte(
                "alumnos-activos",
                "Alumnos activos",
                "Cuántos y cuáles alumnos están activos actualmente en la escuela.",
                "Alumnos",
                "E716",
                "/reportes/alumnos-activos"), 

            new Reporte(
                "alumnos-por-grupo",
                "Alumnos por grupo",
                "Lista de alumnos inscritos en cada grupo del periodo.",
                "Grupos",
                "E902",
                "/reportes/alumnos-por-grupo"),
            
        };

        public IReadOnlyList<string> Categorias =>
            _reportes.Select(r => r.Categoria).Distinct().OrderBy(c => c).ToList();

        /// <param name="categoria">"" = todas.</param>
        public List<Reporte> Buscar(string texto, string categoria)
        {
            var q = Normalizar(texto.Trim());
            return _reportes
                .Where(r => q.Length == 0
                         || Normalizar(r.Nombre).Contains(q)
                         || Normalizar(r.Descripcion).Contains(q))
                .Where(r => categoria.Length == 0 || r.Categoria == categoria)
                .OrderBy(r => r.Categoria).ThenBy(r => r.Nombre)
                .ToList();
        }

        private static string Normalizar(string? s)
        {
            var sb = new StringBuilder();
            foreach (var c in (s ?? "").Normalize(NormalizationForm.FormD))
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                    sb.Append(c);
            return sb.ToString().ToLowerInvariant();
        }
    }
}
