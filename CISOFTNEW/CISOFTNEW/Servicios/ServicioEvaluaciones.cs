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

        /// <summary>
        /// Lo que vale el 100 % (por ejemplo 7 participaciones). null = se califica de 0 a 100 directo.
        /// Con máximo, la calificación guardada es lo que obtuvo el alumno (4) y cuenta como 4 / 7 x 100.
        /// </summary>
        public decimal? Maximo { get; set; }

        public int Orden { get; set; }

        /// <summary>
        /// Columna fija de asistencia (una por grupo; no se elimina ni se renombra). En ella el máximo
        /// son los días de clase y lo capturado son las FALTAS: 2 faltas de 40 días = 95 %.
        /// </summary>
        public bool EsAsistencia { get; set; }

        /// <summary>Asistencia sin días de clase: todavía no se puede calificar.</summary>
        public bool SinDiasDeClase => EsAsistencia && Maximo is null;

        /// <summary>Lo más que se puede capturar en una celda: el máximo (o los días de clase), o 100.</summary>
        public decimal Tope => Maximo ?? 100;

        /// <summary>Porcentaje (0 a 100) de una calificación capturada en esta columna, sin redondear.</summary>
        public decimal Porcentaje(decimal valor) =>
            EsAsistencia
                ? Maximo is decimal dias ? (dias - valor) / dias * 100 : 0
                : Maximo is decimal m ? valor / m * 100 : valor;

        /// <summary>
        /// Lo capturado vale el 100 % exacto (sin redondeos): 0 faltas en asistencia, el máximo en una
        /// columna con máximo, o 100.
        /// </summary>
        public bool EsPerfecta(decimal valor) =>
            EsAsistencia
                ? Maximo is not null && valor == 0
                : valor == Tope;
    }

    /// <summary>
    /// Hoja de evaluación de un grupo: columnas, alumnos y calificaciones (de 0 a 100, o de 0 al
    /// máximo de la columna).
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

        /// <summary>
        /// Lo capturado por (columna, alumno), tal cual: en una columna con máximo es lo que obtuvo el
        /// alumno (4 de 7), no el porcentaje. Una celda vacía no está en el diccionario.
        /// </summary>
        public Dictionary<(int Columna, int Alumno), decimal> Calificaciones { get; init; } = new();

        // ---- Calculado ----

        public bool Evaluado => FechaEvaluado is not null;

        public decimal SumaPonderaciones => Columnas.Sum(c => c.Ponderacion);

        /// <summary>La columna fija de asistencia; null en un grupo evaluado antes de que existiera.</summary>
        public ColumnaEvaluacion? ColumnaAsistencia => Columnas.FirstOrDefault(c => c.EsAsistencia);

        public decimal? Calificacion(int columna, int alumno) =>
            Calificaciones.TryGetValue((columna, alumno), out decimal valor) ? valor : null;

        /// <summary>Calificación de la celda en porcentaje (0 a 100), sin redondear; null = vacía.</summary>
        public decimal? Porcentaje(ColumnaEvaluacion columna, int alumno) =>
            Calificacion(columna.Id, alumno) is decimal valor ? columna.Porcentaje(valor) : null;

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
                if (Porcentaje(c, alumno) is not decimal valor)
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

            if (ColumnaAsistencia is null)
                return "Falta la columna de asistencia. Vuelve a abrir la evaluación.";

            if (ColumnaAsistencia.SinDiasDeClase)
                return "Captura los días de clase en la columna de asistencia (clic en su encabezado).";

            if (Faltantes > 0)
                return $"Faltan {Faltantes} {(Faltantes == 1 ? "calificación" : "calificaciones")} por capturar.";

            return null;
        }
    }

    /// <summary>Alumno del reporte "Alumnos por grupo", con su promedio del bimestre.</summary>
    /// <param name="Promedio">Promedio final ponderado; null = el grupo no tiene evaluación o el alumno no tiene calificaciones.</param>
    /// <param name="PromedioCompleto">false = promedio parcial (le faltan calificaciones).</param>
    public record AlumnoDelGrupo(int Id, string Nombre, string? Telefono, string? Correo, bool Activo,
                                 decimal? Promedio, bool PromedioCompleto)
    {
        /// <summary>Nombre(s) del alumno ("SANTIAGO ALAIN"); null si el SP todavía no los manda por separado.</summary>
        public string? Nombres { get; init; }

        /// <summary>Apellidos ("ARELLANES ARAIZA"); null si el SP todavía no los manda por separado.</summary>
        public string? Apellidos { get; init; }
    }

    /// <summary>Alumno del reporte de calificaciones: sus datos, su promedio y lo capturado en cada rubro.</summary>
    /// <param name="Calificaciones">Lo capturado, en el mismo orden que <see cref="CalificacionesGrupo.Columnas"/>
    /// (en una columna con máximo es lo que obtuvo: 4 de 7); null = celda vacía.</param>
    public record AlumnoCalificado(AlumnoDelGrupo Alumno, List<decimal?> Calificaciones);

    /// <summary>Calificaciones de un grupo para el reporte: rubros en orden y alumnos.</summary>
    public record CalificacionesGrupo(List<ColumnaEvaluacion> Columnas, List<AlumnoCalificado> Alumnos)
    {
        /// <summary>0 faltas en la columna de asistencia (que ya tiene días de clase).</summary>
        public bool AsistenciaPerfecta(AlumnoCalificado a)
        {
            int i = Columnas.FindIndex(c => c.EsAsistencia);
            return i >= 0 && a.Calificaciones[i] is decimal faltas && Columnas[i].EsPerfecta(faltas);
        }

        /// <summary>100 % en todas las columnas, incluida la asistencia (sin redondeos).</summary>
        public bool CalificacionPerfecta(AlumnoCalificado a) =>
            Columnas.Any(c => c.EsAsistencia)
            && Columnas.Select((c, i) => a.Calificaciones[i] is decimal v && c.EsPerfecta(v)).All(x => x);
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
                Columnas = EnOrden(ds.Tables[1].Rows.Cast<DataRow>().Select(LeerColumna)),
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
        /// de error si no es un número de 0 a 100 (o de 0 al máximo de la columna).
        /// </summary>
        public static string? Leer(string? texto, ColumnaEvaluacion columna, out decimal? valor)
        {
            valor = null;
            texto = (texto ?? "").Trim().Replace(',', '.');

            if (texto.Length == 0)
                return null;

            if (!decimal.TryParse(texto, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal numero))
                return $"\"{texto}\" no es un número.";

            if (columna.EsAsistencia)
            {
                if (columna.Maximo is not decimal dias)
                    return "Captura primero los días de clase (clic en el encabezado de la columna).";

                if (numero < 0 || numero > dias || numero != Math.Floor(numero))
                    return $"Las faltas deben ser un número entero entre 0 y {dias:0} (los días de clase).";

                valor = numero;
                return null;
            }

            if (numero < 0 || numero > columna.Tope)
                return columna.Maximo is decimal m
                    ? $"Debe estar entre 0 y {m:0.##} (el máximo de la columna)."
                    : "La calificación debe estar entre 0 y 100.";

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

        /// <summary>Agrega una columna al final (maximo null = de 0 a 100). Regresa un mensaje de error, o null.</summary>
        public string? AgregarColumna(HojaEvaluacion hoja, string nombre, decimal ponderacion, decimal? maximo)
        {
            DataSet? ds = null;
            string? error = Intentar(out ds,
                P("@Option", "ADDCOL"),
                P("@GroupId", hoja.GrupoId),
                P("@ColumnName", nombre.Trim()),
                Peso(ponderacion),
                Maximo(maximo),
                P("@UserId", SesionActual.Usuario?.UserId));

            if (error is not null)
                return error;

            hoja.Columnas.Add(new ColumnaEvaluacion
            {
                Id = Convert.ToInt32(ds!.Tables[0].Rows[0]["EvaluationColumnId"]),
                Nombre = nombre.Trim(),
                Ponderacion = ponderacion,
                Maximo = maximo,
                Orden = hoja.Columnas.Count == 0 ? 1 : hoja.Columnas.Max(c => c.Orden) + 1
            });

            return null;
        }

        /// <summary>
        /// Cambia nombre, ponderación y máximo de una columna. El SP no deja poner ni quitar el máximo
        /// si la columna ya tiene calificaciones, ni bajarlo a menos de lo que ya tiene un alumno.
        /// Regresa un mensaje de error, o null.
        /// </summary>
        public string? EditarColumna(ColumnaEvaluacion columna, string nombre, decimal ponderacion, decimal? maximo)
        {
            string? error = Intentar(
                P("@Option", "EDITCOL"),
                P("@EvaluationColumnId", columna.Id),
                P("@ColumnName", nombre.Trim()),
                Peso(ponderacion),
                Maximo(maximo));

            if (error is not null)
                return error;

            if (!columna.EsAsistencia)   // la asistencia conserva su nombre (el SP lo ignora)
                columna.Nombre = nombre.Trim();
            columna.Ponderacion = ponderacion;
            columna.Maximo = maximo;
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

        /// <summary>
        /// Alumnos con inscripción vigente en el grupo, con teléfono, correo y promedio del bimestre.
        /// Solo lectura: no le aplica la plantilla de evaluación a un grupo que nunca se abrió.
        /// </summary>
        public List<AlumnoDelGrupo> AlumnosConPromedio(int grupoId) => LeerReporte(grupoId).Alumnos;

        /// <summary>
        /// Rubros del grupo y, de cada alumno con inscripción vigente, lo capturado en cada rubro y su
        /// promedio (para el reporte de calificaciones). Solo lectura, como <see cref="AlumnosConPromedio"/>.
        /// </summary>
        public CalificacionesGrupo Calificaciones(int grupoId)
        {
            var (hoja, alumnos) = LeerReporte(grupoId);
            var columnas = hoja.Columnas;   // ya vienen en orden (asistencia primero)

            return new CalificacionesGrupo(
                columnas,
                alumnos
                    .Select(a => new AlumnoCalificado(
                        a,
                        columnas.Select(c => hoja.Calificacion(c.Id, a.Id)).ToList()))
                    .ToList());
        }

        /// <summary>Lee con la opción REPORT del SP la hoja (columnas y calificaciones) y los alumnos con su promedio.</summary>
        private static (HojaEvaluacion Hoja, List<AlumnoDelGrupo> Alumnos) LeerReporte(int grupoId)
        {
            DataSet ds = EjecutarSP(
                P("@Option", "REPORT"),
                P("@GroupId", grupoId));

            var datos = ds.Tables[1].Rows.Cast<DataRow>().ToList();

            // Se arma una hoja para calcular el promedio igual que en la pantalla de Evaluación
            var hoja = new HojaEvaluacion
            {
                GrupoId = grupoId,
                Columnas = EnOrden(ds.Tables[0].Rows.Cast<DataRow>().Select(LeerColumna))
            };

            foreach (DataRow r in ds.Tables[2].Rows)
            {
                hoja.Calificaciones[(Convert.ToInt32(r["EvaluationColumnId"]), Convert.ToInt32(r["StudentId"]))] =
                    Convert.ToDecimal(r["Score"]);
            }

            var alumnos = datos
                .Select(r =>
                {
                    int id = Convert.ToInt32(r["StudentId"]);
                    var (promedio, completo) = hoja.Promedio(id);

                    // Las partes del nombre llegan cuando ya se ejecutó la versión nueva de NewCisoft_Evaluations.sql
                    bool partes = r.Table.Columns.Contains("FirstName");

                    return new AlumnoDelGrupo(
                        id,
                        UnEspacio(Texto(r, "StudentName")),
                        Opcional(Texto(r, "PersonalPhone")),
                        Opcional(Texto(r, "Email")),
                        r["IsActive"] != DBNull.Value && Convert.ToBoolean(r["IsActive"]),
                        promedio,
                        completo)
                    {
                        Nombres = partes ? Opcional(UnEspacio($"{Texto(r, "FirstName")} {Texto(r, "SecondName")}")) : null,
                        Apellidos = partes ? Opcional(UnEspacio($"{Texto(r, "PaternalSurname")} {Texto(r, "MaternalSurname")}")) : null
                    };
                })
                .ToList();

            return (hoja, alumnos);
        }

        // ---------- Auxiliares ----------

        /// <summary>
        /// La columna de asistencia siempre va primero, antes de todas; las demás en su orden. Las que
        /// se agregan después quedan al final (<see cref="AgregarColumna"/>).
        /// </summary>
        private static List<ColumnaEvaluacion> EnOrden(IEnumerable<ColumnaEvaluacion> columnas) =>
            columnas.OrderBy(c => c.EsAsistencia ? 0 : 1).ThenBy(c => c.Orden).ToList();

        private static string UnEspacio(string s) => string.Join(" ", s.Split(' ', StringSplitOptions.RemoveEmptyEntries));

        private static ColumnaEvaluacion LeerColumna(DataRow r) => new()
        {
            Id = Convert.ToInt32(r["EvaluationColumnId"]),
            Nombre = Texto(r, "ColumnName"),
            Ponderacion = Convert.ToDecimal(r["Weight"]),
            Maximo = r["MaxValue"] is DBNull ? null : Convert.ToDecimal(r["MaxValue"]),
            Orden = Convert.ToInt32(r["SortOrder"]),
            // La columna llega cuando ya se ejecutó Sql/AgregarColumnaAsistencia.sql y el SP nuevo
            EsAsistencia = r.Table.Columns.Contains("IsAttendance")
                           && r["IsAttendance"] != DBNull.Value
                           && Convert.ToBoolean(r["IsAttendance"])
        };

        private static string? Opcional(string texto) =>
            texto.Length == 0 || texto == "-" ? null : texto;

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

        private static SqlParameter Maximo(decimal? maximo) =>
            new SqlParameter("@MaxValue", SqlDbType.Decimal) { Precision = 5, Scale = 2, Value = (object?)maximo ?? DBNull.Value };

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
