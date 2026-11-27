using System.Data;
using System.Globalization;
using Microsoft.Data.SqlClient;

namespace CISOFTNEW.Servicios
{
    /// <summary>Columna de la evaluación de un grupo (Participación, Tareas, Examen oral...).</summary>
    public class ColumnaEvaluacion
    {
        public int Id { get; set; }

        public string Nombre { get; set; } = "";

        /// <summary>Porcentaje con el que cuenta en el promedio (0 a 100).</summary>
        public decimal Ponderacion { get; set; }

        public int Orden { get; set; }
    }

    /// <summary>
    /// Hoja de evaluación de un grupo: columnas, alumnos y calificaciones (0 a 100).
    /// Cada periodo es un bimestre, así que un grupo tiene una sola hoja.
    /// </summary>
    public class HojaEvaluacion
    {
        public int GrupoId { get; init; }

        public string Grupo { get; init; } = "";

        public string Nivel { get; init; } = "";

        public string Maestro { get; init; } = "";

        public string Periodo { get; init; } = "";

        public string DescripcionPeriodo { get; init; } = "";

        public bool PeriodoActivo { get; init; }

        /// <summary>Plantilla que se le aplicó la primera vez: "NORMAL" o "C" (con examen oral).</summary>
        public string Plantilla { get; init; } = "";

        /// <summary>Cuándo lo marcó el maestro como evaluado; null = todavía se puede editar.</summary>
        public DateTime? FechaEvaluado { get; set; }

        public List<ColumnaEvaluacion> Columnas { get; init; } = new();

        public List<AlumnoInscrito> Alumnos { get; init; } = new();

        /// <summary>Calificación por (columna, alumno). Una celda vacía no está en el diccionario.</summary>
        public Dictionary<(int Columna, int Alumno), decimal> Calificaciones { get; init; } = new();

        // ---- Calculado ----

        public bool Evaluado => FechaEvaluado is not null;

        public decimal SumaPonderaciones => Columnas.Sum(c => c.Ponderacion);

        public decimal? Calificacion(int columna, int alumno) =>
            Calificaciones.TryGetValue((columna, alumno), out decimal valor) ? valor : null;

        /// <summary>
        /// Promedio ponderado del alumno con las columnas que ya tiene capturadas. Completo = tiene
        /// todas; si no, es un promedio parcial. null = no tiene ninguna calificación.
        /// </summary>
        public (decimal? Promedio, bool Completo) Promedio(int alumno)
        {
            decimal suma = 0, pesos = 0;
            int capturadas = 0;

            foreach (ColumnaEvaluacion c in Columnas)
            {
                if (Calificacion(c.Id, alumno) is not decimal valor)
                    continue;

                capturadas++;
                suma += valor * c.Ponderacion;
                pesos += c.Ponderacion;
            }

            if (capturadas == 0)
                return (null, false);

            // Columnas con ponderación 0: cuentan como capturadas pero no mueven el promedio
            decimal? promedio = pesos == 0 ? null : Math.Round(suma / pesos, 1, MidpointRounding.AwayFromZero);

            return (promedio, capturadas == Columnas.Count);
        }

        /// <summary>Celdas vacías (alumnos × columnas sin calificación).</summary>
        public int Faltantes =>
            Columnas.Count * Alumnos.Count
            - Calificaciones.Count(k => Columnas.Any(c => c.Id == k.Key.Columna) && Alumnos.Any(a => a.Id == k.Key.Alumno));

        /// <summary>Promedio del grupo con los promedios de los alumnos que ya tienen alguno.</summary>
        public decimal? PromedioGrupo
        {
            get
            {
                var promedios = Alumnos
                    .Select(a => Promedio(a.Id).Promedio)
                    .OfType<decimal>()
                    .ToList();

                return promedios.Count == 0
                    ? null
                    : Math.Round(promedios.Average(), 1, MidpointRounding.AwayFromZero);
            }
        }

        /// <summary>Por qué todavía no se puede marcar como evaluado; null = ya se puede.</summary>
        public string? MotivoNoFinalizable()
        {
            if (Columnas.Count == 0)
                return "Agrega al menos una columna.";

            if (SumaPonderaciones != 100)
                return $"Las ponderaciones suman {SumaPonderaciones:0.#} %; deben sumar 100 %.";

            if (Alumnos.Count == 0)
                return "El grupo no tiene alumnos inscritos.";

            if (Faltantes > 0)
                return $"Faltan {Faltantes} {(Faltantes == 1 ? "calificación" : "calificaciones")} por capturar.";

            return null;
        }
    }

    /// <summary>
    /// Evaluaciones de los grupos. Lee y guarda con el SP dbo.NewCisoft_Evaluations
    /// (Sql/NewCisoft_Evaluations.sql). No guarda nada en memoria: cada hoja se lee al abrirla.
    /// </summary>
    public class ServicioEvaluaciones
    {
        private const string SP = "dbo.NewCisoft_Evaluations";

        /// <summary>Calificación mínima aprobatoria (escala de 0 a 100).</summary>
        public const decimal Minima = 70;

        /// <summary>Hoja de evaluación del grupo. La primera vez el SP le copia la plantilla (NORMAL o C).</summary>
        public HojaEvaluacion Cargar(int grupoId)
        {
            DataSet ds = EjecutarSP(
                P("@Option", "GRID"),
                P("@GroupId", grupoId),
                P("@UserId", SesionActual.Usuario?.UserId));

            if (ds.Tables[0].Rows.Count == 0)
                throw new InvalidOperationException("No se encontró el grupo.");

            DataRow g = ds.Tables[0].Rows[0];

            var hoja = new HojaEvaluacion
            {
                GrupoId = grupoId,
                Grupo = Texto(g, "GroupName"),
                Nivel = Texto(g, "LevelCode"),
                Maestro = Texto(g, "TeacherName"),
                Periodo = Texto(g, "PeriodCode"),
                DescripcionPeriodo = Texto(g, "PeriodDescription"),
                PeriodoActivo = g["PeriodIsActive"] != DBNull.Value && Convert.ToBoolean(g["PeriodIsActive"]),
                Plantilla = Texto(g, "TemplateCode"),
                FechaEvaluado = g["FinalizedDate"] is DBNull ? null : Convert.ToDateTime(g["FinalizedDate"]),
                Columnas = ds.Tables[1].Rows
                    .Cast<DataRow>()
                    .Select(r => new ColumnaEvaluacion
                    {
                        Id = Convert.ToInt32(r["EvaluationColumnId"]),
                        Nombre = Texto(r, "ColumnName"),
                        Ponderacion = Convert.ToDecimal(r["Weight"]),
                        Orden = Convert.ToInt32(r["SortOrder"])
                    })
                    .ToList(),
                Alumnos = ds.Tables[2].Rows
                    .Cast<DataRow>()
                    .Select(r => new AlumnoInscrito(Convert.ToInt32(r["StudentId"]), Texto(r, "StudentName")))
                    .ToList()
            };

            foreach (DataRow r in ds.Tables[3].Rows)
            {
                hoja.Calificaciones[(Convert.ToInt32(r["EvaluationColumnId"]), Convert.ToInt32(r["StudentId"]))] =
                    Convert.ToDecimal(r["Score"]);
            }

            return hoja;
        }

        /// <summary>
        /// Lee lo que se escribió en una celda: "" = vacía, "85", "85.5" o "85,5". Regresa un mensaje
        /// de error si no es un número de 0 a 100.
        /// </summary>
        public static string? Leer(string? texto, out decimal? valor)
        {
            valor = null;
            texto = (texto ?? "").Trim().Replace(',', '.');

            if (texto.Length == 0)
                return null;

            if (!decimal.TryParse(texto, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal numero))
                return $"\"{texto}\" no es un número.";

            if (numero < 0 || numero > 100)
                return "La calificación debe estar entre 0 y 100.";

            valor = Math.Round(numero, 2, MidpointRounding.AwayFromZero);
            return null;
        }

        /// <summary>Guarda una celda (null = la borra) y actualiza la hoja. Regresa un mensaje de error, o null.</summary>
        public string? GuardarCalificacion(HojaEvaluacion hoja, int columnaId, int alumnoId, decimal? valor)
        {
            string? error = Intentar(
                P("@Option", "SCORE"),
                P("@EvaluationColumnId", columnaId),
                P("@StudentId", alumnoId),
                new SqlParameter("@Score", SqlDbType.Decimal) { Precision = 5, Scale = 2, Value = (object?)valor ?? DBNull.Value },
                P("@UserId", SesionActual.Usuario?.UserId));

            if (error is not null)
                return error;

            if (valor is decimal v)
                hoja.Calificaciones[(columnaId, alumnoId)] = v;
            else
                hoja.Calificaciones.Remove((columnaId, alumnoId));

            return null;
        }

        /// <summary>Agrega una columna al final. Regresa un mensaje de error, o null.</summary>
        public string? AgregarColumna(HojaEvaluacion hoja, string nombre, decimal ponderacion)
        {
            DataSet? ds = null;
            string? error = Intentar(out ds,
                P("@Option", "ADDCOL"),
                P("@GroupId", hoja.GrupoId),
                P("@ColumnName", nombre.Trim()),
                Peso(ponderacion),
                P("@UserId", SesionActual.Usuario?.UserId));

            if (error is not null)
                return error;

            hoja.Columnas.Add(new ColumnaEvaluacion
            {
                Id = Convert.ToInt32(ds!.Tables[0].Rows[0]["EvaluationColumnId"]),
                Nombre = nombre.Trim(),
                Ponderacion = ponderacion,
                Orden = hoja.Columnas.Count == 0 ? 1 : hoja.Columnas.Max(c => c.Orden) + 1
            });

            return null;
        }

        /// <summary>Cambia nombre y ponderación de una columna. Regresa un mensaje de error, o null.</summary>
        public string? EditarColumna(ColumnaEvaluacion columna, string nombre, decimal ponderacion)
        {
            string? error = Intentar(
                P("@Option", "EDITCOL"),
                P("@EvaluationColumnId", columna.Id),
                P("@ColumnName", nombre.Trim()),
                Peso(ponderacion));

            if (error is not null)
                return error;

            columna.Nombre = nombre.Trim();
            columna.Ponderacion = ponderacion;
            return null;
        }

        /// <summary>Elimina una columna con sus calificaciones. Regresa un mensaje de error, o null.</summary>
        public string? EliminarColumna(HojaEvaluacion hoja, ColumnaEvaluacion columna)
        {
            string? error = Intentar(
                P("@Option", "DELCOL"),
                P("@EvaluationColumnId", columna.Id));

            if (error is not null)
                return error;

            hoja.Columnas.Remove(columna);

            foreach (var clave in hoja.Calificaciones.Keys.Where(k => k.Columna == columna.Id).ToList())
                hoja.Calificaciones.Remove(clave);

            return null;
        }

        /// <summary>Marca el grupo como evaluado (queda de solo lectura). Regresa un mensaje de error, o null.</summary>
        public string? MarcarEvaluado(HojaEvaluacion hoja)
        {
            string? error = Intentar(
                P("@Option", "FINALIZE"),
                P("@GroupId", hoja.GrupoId),
                P("@UserId", SesionActual.Usuario?.UserId));

            if (error is not null)
                return error;

            hoja.FechaEvaluado = DateTime.Now;
            return null;
        }

        /// <summary>Quita la marca de evaluado para poder corregir. Regresa un mensaje de error, o null.</summary>
        public string? Reabrir(HojaEvaluacion hoja)
        {
            string? error = Intentar(
                P("@Option", "REOPEN"),
                P("@GroupId", hoja.GrupoId));

            if (error is not null)
                return error;

            hoja.FechaEvaluado = null;
            return null;
        }

        // ---------- Auxiliares ----------

        private static string? Intentar(params SqlParameter[] parametros) =>
            Intentar(out _, parametros);

        private static string? Intentar(out DataSet? ds, params SqlParameter[] parametros)
        {
            ds = null;

            try
            {
                ds = EjecutarSP(parametros);
                return null;
            }
            catch (SqlException ex)
            {
                // Los RAISERROR del SP llegan aquí con su mensaje
                return ex.Message;
            }
        }

        private static SqlParameter Peso(decimal ponderacion) =>
            new SqlParameter("@Weight", SqlDbType.Decimal) { Precision = 5, Scale = 2, Value = ponderacion };

        // Convierte null de C# en NULL de SQL
        private static SqlParameter P(string nombre, object? valor) =>
            new SqlParameter(nombre, valor ?? DBNull.Value);

        private static string Texto(DataRow r, string columna) =>
            r[columna] == DBNull.Value ? "" : Convert.ToString(r[columna])?.Trim() ?? "";

        private static DataSet EjecutarSP(params SqlParameter[] parametros) =>
            CISOFTDataOperations.Database.DataOperations.ExecuteProcedure(
                CISOFTDataOperations.Database.Connection.NewCiSoft(),
                SP,
                parametros);
    }
}
