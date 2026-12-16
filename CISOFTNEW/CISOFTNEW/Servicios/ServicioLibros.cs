using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Globalization;
using System.Text;
using Microsoft.Data.SqlClient;

namespace CISOFTNEW.Servicios
{
    /// <summary>Libro de los cursos. Las existencias salen del inventario de SOCOADA (solo lectura).</summary>
    public class Libro
    {
        public int Id { get; set; }

        /// <summary>Código del inventario (FC1, PSSG...). Se captura al dar de alta y ya no cambia.</summary>
        [StringLength(30, ErrorMessage = "Máximo 30 caracteres.")]
        public string? Codigo { get; set; }

        [Required(ErrorMessage = "Escribe el nombre del libro.")]
        [StringLength(100, ErrorMessage = "Máximo 100 caracteres.")]
        public string? Descripcion { get; set; }

        /// <summary>Existencias en el inventario (0 si el libro no aparece en él).</summary>
        public int Existencias { get; set; }

        /// <summary>Niveles activos que usan el libro, por ejemplo "1A, 1AKIDS, 1B".</summary>
        public string Niveles { get; set; } = "";

        public bool Activo { get; set; } = true;

        public Libro Clonar() => (Libro)MemberwiseClone();
    }

    /// <summary>Nivel del catálogo con el libro que tiene asignado (cada nivel tiene uno o ninguno).</summary>
    public record NivelDeLibro(int Id, string Codigo, bool Activo, int? LibroId, string? Libro);

    /// <summary>
    /// Punto único de acceso a los libros para todas las pantallas.
    /// Lee y guarda con el SP dbo.NewCisoft_Books.
    /// </summary>
    public class ServicioLibros
    {
        private const string SP = "dbo.NewCisoft_Books";
        private const string SP_NIVELES = "dbo.NewCisoft_BookLevels";

        // Se carga una vez y se reutiliza en cada búsqueda (la búsqueda corre con cada tecla).
        private List<Libro>? _libros;

        public IReadOnlyList<string> Estados { get; } = new[] { "Activo", "Inactivo" };

        /// <param name="estado">"" = todos, "Activo" o "Inactivo".</param>
        public List<Libro> Buscar(string texto, string estado)
        {
            _libros ??= CargarDeBase();

            var q = Normalizar(texto.Trim());
            return _libros
                .Where(l => q.Length == 0
                         || Normalizar(l.Descripcion).Contains(q)
                         || Normalizar(l.Codigo).Contains(q)
                         || Normalizar(l.Niveles).Contains(q))
                .Where(l => estado.Length == 0 || l.Activo == (estado == "Activo"))
                .ToList();   // ya vienen ordenados del SP: primero los actuales
        }

        /// <summary>Obliga a volver a leer de la base (y del inventario) en la siguiente búsqueda.</summary>
        public void Recargar() => _libros = null;

        /// <summary>Niveles no eliminados con su libro actual, en orden 1A, 1AKIDS, 1B... (SP: LEVELS).</summary>
        public List<NivelDeLibro> Niveles()
        {
            DataSet ds = EjecutarSP(SP_NIVELES,
                new SqlParameter("@Option", SqlDbType.VarChar, 10) { Value = "LEVELS" });

            if (ds == null || ds.Tables.Count == 0)
                return new();

            return ds.Tables[0].Rows
                .Cast<DataRow>()
                .Select(r => new NivelDeLibro(
                    Convert.ToInt32(r["LevelId"]),
                    Convert.ToString(r["LevelCode"])?.Trim() ?? "",
                    Convert.ToBoolean(r["IsActive"]),
                    r["BookId"] == DBNull.Value ? null : Convert.ToInt32(r["BookId"]),
                    r["BookDescription"] == DBNull.Value ? null : Convert.ToString(r["BookDescription"])?.Trim()))
                .OrderBy(n => ServicioGrupos.ClaveOrden(n.Codigo))
                .ToList();
        }

        /// <summary>
        /// Guarda (alta o cambio) y, si <paramref name="niveles"/> no es null, deja al libro exactamente
        /// con esos niveles: los que tenían otro libro se mueven a este y los que se quitaron quedan sin
        /// libro. Regresa un mensaje de error, o null si se guardó.
        /// </summary>
        public string? Guardar(Libro libro, IReadOnlyCollection<int>? niveles = null)
        {
            string? error = GuardarLibro(libro);
            if (error is not null || niveles is null)
                return error;

            // En un alta, el Id se busca por el código (es único) para asignarle los niveles
            if (libro.Id == 0)
            {
                string codigo = (libro.Codigo ?? "").Trim().ToUpperInvariant();
                _libros ??= CargarDeBase();
                libro.Id = _libros.FirstOrDefault(l => string.Equals(l.Codigo, codigo, StringComparison.OrdinalIgnoreCase))?.Id ?? 0;
                if (libro.Id == 0)
                    return "El libro se guardó, pero no se encontró para asignarle los niveles. Asígnalos desde Editar.";
            }

            try
            {
                EjecutarSP(SP_NIVELES,
                    new SqlParameter("@Option", SqlDbType.VarChar, 10) { Value = "ASSIGN" },
                    new SqlParameter("@BookId", SqlDbType.Int) { Value = libro.Id },
                    new SqlParameter("@LevelIds", SqlDbType.VarChar, -1) { Value = string.Join(",", niveles) });
            }
            catch (SqlException ex)
            {
                // libro.Id ya quedó puesto: si se vuelve a guardar, se actualiza en lugar de darlo de alta otra vez
                return "El libro se guardó, pero no se pudieron asignar los niveles: " + ex.Message;
            }

            Recargar();
            return null;
        }

        private string? GuardarLibro(Libro libro)
        {
            string codigo = (libro.Codigo ?? "").Trim().ToUpperInvariant();
            string descripcion = (libro.Descripcion ?? "").Trim();

            try
            {
                if (libro.Id == 0)
                {
                    EjecutarSP(SP,
                        new SqlParameter("@Option", SqlDbType.VarChar, 10) { Value = "INSERT" },
                        new SqlParameter("@BookCode", SqlDbType.VarChar, 30) { Value = codigo },
                        new SqlParameter("@BookDescription", SqlDbType.NVarChar, 100) { Value = descripcion },
                        new SqlParameter("@IsActive", SqlDbType.Bit) { Value = libro.Activo });
                }
                else
                {
                    // El código no se manda: no se puede cambiar.
                    EjecutarSP(SP,
                        new SqlParameter("@Option", SqlDbType.VarChar, 10) { Value = "UPDATE" },
                        new SqlParameter("@BookId", SqlDbType.Int) { Value = libro.Id },
                        new SqlParameter("@BookDescription", SqlDbType.NVarChar, 100) { Value = descripcion },
                        new SqlParameter("@IsActive", SqlDbType.Bit) { Value = libro.Activo });
                }
            }
            catch (SqlException ex)
            {
                // Los RAISERROR del SP llegan aquí con su mensaje, por ejemplo
                // "Ya existe un libro con el código FC1."
                return ex.Message;
            }

            Recargar();
            return null;
        }

        /// <summary>Elimina un libro. Regresa un mensaje de error, o null si se eliminó.</summary>
        public string? Eliminar(Libro libro)
        {
            try
            {
                EjecutarSP(SP,
                    new SqlParameter("@Option", SqlDbType.VarChar, 10) { Value = "DELETE" },
                    new SqlParameter("@BookId", SqlDbType.Int) { Value = libro.Id });
            }
            catch (SqlException ex) when (ex.Number == 547)
            {
                // Llave foránea: otra tabla (por ejemplo, inscripciones) usa este libro
                return "No se puede eliminar porque hay registros que usan este libro. Desactívalo en su lugar.";
            }
            catch (SqlException ex)
            {
                return ex.Message;
            }

            Recargar();
            return null;
        }

        private static List<Libro> CargarDeBase()
        {
            DataSet ds = EjecutarSP(SP,
                new SqlParameter("@Option", SqlDbType.VarChar, 10) { Value = "LIST" });

            var lista = new List<Libro>();

            if (ds == null || ds.Tables.Count == 0)
                return lista;

            foreach (DataRow r in ds.Tables[0].Rows)
            {
                lista.Add(new Libro
                {
                    Id = Convert.ToInt32(r["BookId"]),
                    Codigo = r["BookCode"] as string,                       // DBNull -> null (libros viejos)
                    Descripcion = Convert.ToString(r["BookDescription"])?.Trim(),
                    Existencias = Convert.ToInt32(r["Stock"]),
                    Niveles = Convert.ToString(r["LevelCodes"]) ?? "",
                    Activo = Convert.ToBoolean(r["IsActive"])
                });
            }

            return lista;
        }

        private static DataSet EjecutarSP(string sp, params SqlParameter[] parametros) =>
            CISOFTDataOperations.Database.DataOperations.ExecuteProcedure(
                CISOFTDataOperations.Database.Connection.NewCiSoft(),
                sp,
                parametros);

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