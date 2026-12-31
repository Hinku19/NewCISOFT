using System.Globalization;
using System.Text;

namespace CISOFTNEW.Servicios
{
    /// <summary>Un reporte que se puede elegir en la pantalla de Reportes.</summary>
    /// <param name="Icono">Código hexadecimal de Segoe MDL2 Assets, por ejemplo "E716".</param>
    /// <param name="Ruta">Pantalla Blazor del reporte, por ejemplo "/reportes/info-alumnos";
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
                "info-alumnos",
                "Información de alumnos",
                "Datos de contacto, tipo de sangre y alergias de los alumnos de una etapa, o de uno solo. Se genera en PDF.",
                "Alumnos",
                "E716",
                "/reportes/info-alumnos"),

            new Reporte(
                "kardex",
                "Kardex del alumno",
                "Todos los grupos en los que ha estado un alumno: ciclo, grupo, nivel, maestro, horario, salón, fecha de inscripción y promedio final. Se genera en PDF.",
                "Alumnos",
                "E81C",
                "/reportes/kardex"),

            new Reporte(
                "alumnos-por-grupo",
                "Alumnos por grupo",
                "Alumnos de los grupos que elijas de una etapa, con teléfono, correo y promedio del bimestre. Un grupo por hoja, en PDF, o en Excel para filtrar y ordenar.",
                "Grupos",
                "E902",
                "/reportes/alumnos-por-grupo"),

            new Reporte(
                "inscripciones-etapa",
                "Inscripciones por etapa",
                "Cursos de una etapa con su nivel, horario, profesor y alumnos inscritos. Se genera en PDF.",
                "Grupos",
                "E8A5",
                "/reportes/inscripciones-etapa"),

            new Reporte(
                "calificaciones",
                "Calificaciones",
                "Promedios de los grupos evaluados de una etapa, por alumno (con cada rubro), por grupo (aprobados y reprobados) o la boleta de un alumno. Se genera en PDF.",
                "Grupos",
                "E9D2",
                "/reportes/calificaciones"),

            new Reporte(
                "lista-asistencia",
                "Lista de asistencia",
                "Lista para pasar asistencia de los grupos que elijas, por grupo o maestro: 4 semanas de lunes a viernes y examen. En PDF.",
                "Grupos",
                "E787",
                "/reportes/lista-asistencia"),

            new Reporte(
                "asistencia-calificacion-perfecta",
                "Asistencia y calificación perfecta",
                "Alumnos de los grupos evaluados de una etapa con 0 faltas en el bimestre y/o con 100 en todas las columnas. Listado interno en PDF y hojas para el cuadro de honor.",
                "Grupos",
                "E734",
                "/reportes/asistencia-calificacion-perfecta"),

            new Reporte(
                "pagos",
                "Reporte de pagos",
                "Abonos aplicados y cancelados de un periodo, de un grupo o el historial de un alumno, con factura, importe, fecha y estatus. Filtra por fechas y estatus. En PDF o en Excel.",
                "Pagos",
                "E8C7",
                "/reportes/pagos"),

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
