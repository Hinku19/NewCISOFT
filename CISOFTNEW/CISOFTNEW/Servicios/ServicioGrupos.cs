using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;

namespace CISOFTNEW.Servicios
{
    /// <summary>Grupo de un periodo escolar (1A - 1, 2B KIDS - 2...).</summary>
    public class Grupo
    {
        public int Id { get; set; }

        public int Codigo { get; set; }

        /// <summary>Por ejemplo "1A KIDS - 2".</summary>
        public string Nombre { get; set; } = "";

        /// <summary>Código del nivel tal como está en el catálogo, por ejemplo "1AKIDS".</summary>
        public string Nivel { get; set; } = "";

        public int Numero { get; set; }

        public int? MaestroId { get; set; }

        public string Maestro { get; set; } = "";

        public int? SalonId { get; set; }

        public string? Salon { get; set; }

        public DateTime? HoraInicio { get; set; }

        public DateTime? HoraFin { get; set; }

        public int Alumnos { get; set; }

        /// <summary>Un grupo inactivo no se edita ni recibe alumnos; los que tenga siguen inscritos.</summary>
        public bool Activo { get; set; } = true;

        /// <summary>Estado de la evaluación del bimestre (cada periodo es un bimestre).</summary>
        public EstadoEvaluacion Evaluacion { get; set; } = EstadoEvaluacion.SinEvaluar;

        // ---- Propiedades calculadas (no se guardan) ----
        public string Horario => HoraInicio is null
            ? "—"
            : HoraFin is null
                ? $"{HoraInicio:HH:mm}"
                : $"{HoraInicio:HH:mm} – {HoraFin:HH:mm}";
    }

    /// <summary>Estado de la evaluación de un grupo (columna "Evaluación" de la pantalla de Grupos).</summary>
    public enum EstadoEvaluacion
    {
        /// <summary>No tiene ninguna calificación capturada.</summary>
        SinEvaluar,

        /// <summary>Tiene alguna calificación, pero el maestro no lo ha marcado como evaluado.</summary>
        EnProceso,

        /// <summary>El maestro lo marcó como evaluado: la hoja queda de solo lectura.</summary>
        Evaluado
    }

    /// <summary>Datos que se capturan al crear o editar un grupo. El resto lo calcula el SP.</summary>
    public class FormularioGrupo : IValidatableObject
    {
        /// <summary>0 = grupo nuevo.</summary>
        public int Id { get; set; }

        /// <summary>Solo se elige al crear: de él salen la descripción y el número del grupo.</summary>
        public int? NivelId { get; set; }

        /// <summary>Nombre del grupo que se edita (p. ej. "2B - 3"); vacío si es nuevo.</summary>
        public string Nombre { get; set; } = "";

        /// <summary>Fecha de alta que se conserva en StarTime/EndTime al cambiar el horario.</summary>
        public DateTime FechaAlta { get; set; } = DateTime.Today;

        [Required(ErrorMessage = "Selecciona el maestro.")]
        public int? MaestroId { get; set; }

        public int? SalonId { get; set; }

        [Required(ErrorMessage = "Indica la hora de inicio.")]
        public TimeOnly? HoraInicio { get; set; }

        public TimeOnly? HoraFin { get; set; }

        public static FormularioGrupo Desde(Grupo g) => new()
        {
            Id = g.Id,
            Nombre = g.Nombre,
            MaestroId = g.MaestroId,
            SalonId = g.SalonId,
            FechaAlta = g.HoraInicio?.Date ?? DateTime.Today,
            HoraInicio = g.HoraInicio is DateTime ini ? TimeOnly.FromDateTime(ini) : null,
            HoraFin = g.HoraFin is DateTime fin ? TimeOnly.FromDateTime(fin) : null
        };

        // El nivel solo es obligatorio al crear (al editar no se muestra)
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (Id == 0 && NivelId is null)
                yield return new ValidationResult("Selecciona el nivel.", new[] { nameof(NivelId) });
        }
    }

    /// <summary>Opción de una lista desplegable (nivel, maestro o salón).</summary>
    public record OpcionCatalogo(int Id, string Texto);

    /// <summary>Alumno inscrito en un grupo (solo inscripciones vigentes; ver Sql/NewCisoft_Groups.sql).</summary>
    /// <param name="Activo">Estado del alumno (Students.IsActive). Una baja no borra sus inscripciones.</param>
    public record AlumnoInscrito(int Id, string Nombre, bool Activo = true);

    /// <summary>
    /// Punto único de acceso a los grupos para todas las pantallas.
    /// Lee y guarda con el SP dbo.NewCisoft_Groups (Sql/NewCisoft_Groups.sql).
    /// Muestra los grupos de un periodo (el activo si no se elige otro); solo los del periodo activo
    /// se crean, editan, mueven o eliminan.
    /// </summary>
    public class ServicioGrupos
    {
        private const string SP = "dbo.NewCisoft_Groups";

        private readonly ServicioPeriodosEscolares _periodos;

        // Se carga una vez y se reutiliza en cada búsqueda (la búsqueda corre con cada tecla).
        private List<Grupo>? _grupos;

        // Periodo que se está viendo; null = el activo (o el más reciente si no hay activo)
        private int? _periodoId;

        public ServicioGrupos(ServicioPeriodosEscolares periodos)
        {
            _periodos = periodos;
        }

        /// <summary>Valor del filtro de salón para ver los grupos que todavía no tienen salón.</summary>
        public const int SinSalon = 0;

        public PeriodoEscolar? PeriodoActivo => _periodos.ObtenerPeriodoActivo();

        /// <summary>Periodos no eliminados, el activo primero y luego del más reciente al más antiguo.</summary>
        public List<PeriodoEscolar> Periodos() => _periodos.Buscar("", "");

        /// <summary>Periodo cuyos grupos se muestran: el elegido, si no el activo, si no el más reciente.</summary>
        public PeriodoEscolar? PeriodoVisto =>
            Periodos().FirstOrDefault(p => p.Id == _periodoId) ?? PeriodoActivo ?? Periodos().FirstOrDefault();

        /// <summary>Cambia el periodo que se muestra.</summary>
        public void VerPeriodo(int periodoId)
        {
            _periodoId = periodoId;
            _grupos = null;
        }

        /// <summary>Grupos del periodo que se está viendo, ordenados de 1A a 5C.</summary>
        /// <param name="activos">true = grupos activos, false = inactivos, null = todos.</param>
        /// <param name="maestroId">null = todos.</param>
        /// <param name="salonId">null = todos, <see cref="SinSalon"/> = grupos sin salón.</param>
        /// <param name="horaInicio">null o "" = todas; si no, "HH:mm" como lo regresa <see cref="HorasConGrupo"/>.</param>
        public List<Grupo> Buscar(string texto, bool? activos, int? maestroId, int? salonId, string? horaInicio)
        {
            _grupos ??= CargarDeBase();

            var q = Normalizar(texto.Trim());
            return _grupos
                .Where(g => q.Length == 0
                         || Normalizar(g.Nombre).Contains(q)
                         || Normalizar(g.Nivel).Contains(q)
                         || Normalizar(g.Maestro).Contains(q)
                         || Normalizar(g.Salon).Contains(q))
                .Where(g => activos is null || g.Activo == activos)
                .Where(g => maestroId is null || g.MaestroId == maestroId)
                .Where(g => salonId is null || (g.SalonId ?? SinSalon) == salonId)
                .Where(g => string.IsNullOrEmpty(horaInicio) || $"{g.HoraInicio:HH:mm}" == horaInicio)
                .ToList();
        }

        /// <summary>Horas de inicio ("HH:mm") de los grupos del periodo que se está viendo, para el filtro.</summary>
        public List<string> HorasConGrupo()
        {
            _grupos ??= CargarDeBase();

            return _grupos
                .Where(g => g.HoraInicio is not null)
                .Select(g => $"{g.HoraInicio:HH:mm}")
                .Distinct()
                .OrderBy(h => h)
                .ToList();
        }

        /// <summary>Maestros que tienen grupos en el periodo que se está viendo, para el filtro.</summary>
        public List<OpcionCatalogo> MaestrosConGrupo()
        {
            _grupos ??= CargarDeBase();

            return _grupos
                .Where(g => g.MaestroId is not null)
                .GroupBy(g => g.MaestroId!.Value)
                .Select(x => new OpcionCatalogo(x.Key, x.First().Maestro))
                .OrderBy(m => m.Texto)
                .ToList();
        }

        /// <summary>Salones que tienen grupos en el periodo que se está viendo, para el filtro.</summary>
        public List<OpcionCatalogo> SalonesConGrupo()
        {
            _grupos ??= CargarDeBase();

            return _grupos
                .Where(g => g.SalonId is not null)
                .GroupBy(g => g.SalonId!.Value)
                .Select(x => new OpcionCatalogo(x.Key, x.First().Salon ?? ""))
                .OrderBy(s => s.Id)
                .ToList();
        }

        /// <summary>
        /// Obliga a volver a leer de la base (y los periodos) en la siguiente búsqueda,
        /// y regresa al periodo activo.
        /// </summary>
        public void Recargar()
        {
            _periodos.Recargar();
            _periodoId = null;
            _grupos = null;
        }

        /// <summary>Alumnos inscritos en un grupo, por apellido.</summary>
        public List<AlumnoInscrito> Alumnos(Grupo grupo)
        {
            DataSet ds = EjecutarSP(
                new SqlParameter("@Option", SqlDbType.VarChar, 10) { Value = "STUDENTS" },
                new SqlParameter("@GroupId", SqlDbType.Int) { Value = grupo.Id });

            if (ds == null || ds.Tables.Count == 0)
                return new();

            // La columna llega cuando ya se ejecutó la versión de Sql/NewCisoft_Groups.sql con IsActive
            bool conEstado = ds.Tables[0].Columns.Contains("IsActive");

            return ds.Tables[0].Rows
                .Cast<DataRow>()
                .Select(r => new AlumnoInscrito(
                    Convert.ToInt32(r["StudentId"]),
                    Convert.ToString(r["StudentName"]) ?? "",
                    !conEstado || Convert.ToBoolean(r["IsActive"])))
                .ToList();
        }

        /// <summary>Grupos activos del periodo activo a los que se puede mover un alumno de <paramref name="origen"/>.</summary>
        public List<Grupo> GruposDestino(Grupo origen)
        {
            _grupos ??= CargarDeBase();
            // Un grupo que el maestro marcó como evaluado ya no recibe alumnos
            return _grupos
                .Where(g => g.Activo && g.Id != origen.Id && g.Evaluacion != EstadoEvaluacion.Evaluado)
                .ToList();   // ya vienen de 1A a 5C
        }

        /// <summary>
        /// Elimina un grupo del periodo activo. Sus inscripciones se conservan (con sus pagos) pero
        /// quedan sin grupo. Regresa un mensaje de error, o null si se eliminó.
        /// </summary>
        // Pendiente: cuando existan los roles de usuario, solo un administrador podrá eliminar
        public string? Eliminar(Grupo grupo)
        {
            try
            {
                EjecutarSP(
                    new SqlParameter("@Option", SqlDbType.VarChar, 10) { Value = "DELETE" },
                    new SqlParameter("@GroupId", SqlDbType.Int) { Value = grupo.Id });
            }
            catch (SqlException ex)
            {
                // Por ejemplo "El grupo ya tiene calificaciones registradas; no se puede eliminar."
                return ex.Message;
            }

            _grupos = null;
            return null;
        }

        /// <summary>
        /// Activa o desactiva un grupo. Sus alumnos siguen inscritos en él.
        /// Regresa un mensaje de error, o null si se guardó.
        /// </summary>
        public string? CambiarEstado(Grupo grupo, bool activo)
        {
            try
            {
                EjecutarSP(
                    new SqlParameter("@Option", SqlDbType.VarChar, 10) { Value = "STATUS" },
                    new SqlParameter("@GroupId", SqlDbType.Int) { Value = grupo.Id },
                    new SqlParameter("@IsActive", SqlDbType.Bit) { Value = activo });
            }
            catch (SqlException ex)
            {
                return ex.Message;
            }

            _grupos = null;
            return null;
        }

        /// <summary>
        /// Cambia de grupo a los alumnos indicados (solo su inscripción en <paramref name="origen"/>).
        /// Regresa un mensaje de error, o null si se movieron.
        /// </summary>
        public string? Mover(Grupo origen, Grupo destino, IEnumerable<int> alumnos)
        {
            string ids = string.Join(",", alumnos);
            if (ids.Length == 0)
                return "Selecciona al menos un alumno.";

            try
            {
                EjecutarSP(
                    new SqlParameter("@Option", SqlDbType.VarChar, 10) { Value = "MOVE" },
                    new SqlParameter("@GroupId", SqlDbType.Int) { Value = origen.Id },
                    new SqlParameter("@TargetGroupId", SqlDbType.Int) { Value = destino.Id },
                    new SqlParameter("@StudentIds", SqlDbType.VarChar, -1) { Value = ids });
            }
            catch (SqlException ex)
            {
                // Por ejemplo "Ana López ya está inscrito en el grupo destino."
                return ex.Message;
            }

            _grupos = null;   // cambió el número de alumnos de los dos grupos
            return null;
        }

        /// <summary>Niveles, maestros y salones activos para el formulario de nuevo grupo.</summary>
        public (List<OpcionCatalogo> Niveles, List<OpcionCatalogo> Maestros, List<OpcionCatalogo> Salones) Catalogos()
        {
            DataSet ds = EjecutarSP(
                new SqlParameter("@Option", SqlDbType.VarChar, 10) { Value = "CATALOGS" });

            List<OpcionCatalogo> Leer(int tabla, string id, string texto) =>
                ds.Tables[tabla].Rows
                    .Cast<DataRow>()
                    .Select(r => new OpcionCatalogo(Convert.ToInt32(r[id]), Convert.ToString(r[texto])?.Trim() ?? ""))
                    .ToList();

            var niveles = Leer(0, "LevelId", "LevelCode")
                .OrderBy(n => ClaveOrden(n.Texto))
                .ToList();

            return (niveles, Leer(1, "TeacherId", "TeacherName"), Leer(2, "ClassroomId", "ClassroomDescription"));
        }

        /// <summary>
        /// Crea un grupo en el periodo activo (Id = 0) o cambia maestro, salón y horario de uno existente.
        /// Regresa un mensaje de error, o null si se guardó.
        /// </summary>
        public string? Guardar(FormularioGrupo grupo)
        {
            if (PeriodoActivo is not PeriodoEscolar periodo)
                return "No hay un periodo escolar activo. Inicia uno antes de crear grupos.";

            if (grupo.HoraFin is not null && grupo.HoraFin <= grupo.HoraInicio)
                return "La hora de fin debe ser posterior a la hora de inicio.";

            // Como en los grupos existentes: la fecha de alta con la hora de la clase
            DateTime fecha = grupo.FechaAlta.Date;

            var parametros = new List<SqlParameter>
            {
                new SqlParameter("@TeacherId", SqlDbType.Int) { Value = grupo.MaestroId },
                new SqlParameter("@ClassroomId", SqlDbType.Int) { Value = (object?)grupo.SalonId ?? DBNull.Value },
                new SqlParameter("@StartTime", SqlDbType.DateTime) { Value = fecha.Add(grupo.HoraInicio!.Value.ToTimeSpan()) },
                new SqlParameter("@EndTime", SqlDbType.DateTime)
                {
                    Value = grupo.HoraFin is TimeOnly fin ? fecha.Add(fin.ToTimeSpan()) : DBNull.Value
                }
            };

            if (grupo.Id == 0)
            {
                parametros.Add(new SqlParameter("@Option", SqlDbType.VarChar, 10) { Value = "INSERT" });
                parametros.Add(new SqlParameter("@PeriodId", SqlDbType.Int) { Value = periodo.Id });
                parametros.Add(new SqlParameter("@LevelId", SqlDbType.Int) { Value = grupo.NivelId });
            }
            else
            {
                // El nivel no se manda: no se puede cambiar
                parametros.Add(new SqlParameter("@Option", SqlDbType.VarChar, 10) { Value = "UPDATE" });
                parametros.Add(new SqlParameter("@GroupId", SqlDbType.Int) { Value = grupo.Id });
            }

            try
            {
                EjecutarSP(parametros.ToArray());
            }
            catch (SqlException ex)
            {
                // Los RAISERROR del SP llegan aquí con su mensaje
                return ex.Message;
            }

            _grupos = null;
            return null;
        }

        /// <summary>
        /// Grupos de cualquier periodo, leídos directo de la base, sin cambiar el periodo que se ve
        /// en la pantalla de Grupos (para los reportes). Ordenados de 1A a 5C.
        /// </summary>
        public List<Grupo> GruposDelPeriodo(int periodoId) => CargarDeBase(periodoId);

        private List<Grupo> CargarDeBase()
        {
            // Sin periodos no hay grupos
            if (PeriodoVisto is not PeriodoEscolar periodo)
                return new();

            return CargarDeBase(periodo.Id);
        }

        private List<Grupo> CargarDeBase(int periodoId)
        {
            DataSet ds = EjecutarSP(
                new SqlParameter("@Option", SqlDbType.VarChar, 10) { Value = "LIST" },
                new SqlParameter("@PeriodId", SqlDbType.Int) { Value = periodoId });

            var lista = new List<Grupo>();

            if (ds == null || ds.Tables.Count == 0)
                return lista;

            // La columna llega cuando ya se ejecutó la versión de Sql/NewCisoft_Groups.sql con evaluaciones
            bool conEvaluacion = ds.Tables[0].Columns.Contains("EvaluationStatus");

            foreach (DataRow r in ds.Tables[0].Rows)
            {
                lista.Add(new Grupo
                {
                    Id = Convert.ToInt32(r["GroupId"]),
                    Codigo = r["GroupCode"] is DBNull ? 0 : Convert.ToInt32(r["GroupCode"]),
                    Nombre = Convert.ToString(r["GroupName"])?.Trim() ?? "",
                    Nivel = Convert.ToString(r["LevelCode"])?.Trim() ?? "",
                    Numero = r["GroupNumber"] is DBNull ? 0 : Convert.ToInt32(r["GroupNumber"]),
                    MaestroId = r["TeacherId"] is DBNull ? null : Convert.ToInt32(r["TeacherId"]),
                    Maestro = Convert.ToString(r["TeacherName"]) ?? "",
                    SalonId = r["ClassroomId"] is DBNull ? null : Convert.ToInt32(r["ClassroomId"]),
                    Salon = r["ClassroomDescription"] as string,              // DBNull -> null
                    HoraInicio = r["StarTime"] is DBNull ? null : Convert.ToDateTime(r["StarTime"]),
                    HoraFin = r["EndTime"] is DBNull ? null : Convert.ToDateTime(r["EndTime"]),
                    Alumnos = Convert.ToInt32(r["StudentCount"]),
                    Activo = Convert.ToBoolean(r["IsActive"]),
                    Evaluacion = !conEvaluacion ? EstadoEvaluacion.SinEvaluar : Convert.ToString(r["EvaluationStatus"]) switch
                    {
                        "EVALUADO" => EstadoEvaluacion.Evaluado,
                        "EN_PROCESO" => EstadoEvaluacion.EnProceso,
                        _ => EstadoEvaluacion.SinEvaluar
                    }
                });
            }

            return lista
                .OrderBy(g => ClaveOrden(g.Nivel))
                .ThenBy(g => g.Numero)
                .ToList();
        }

        /// <summary>
        /// Orden de los niveles: por número, luego letra, y el nivel con sufijo (1AKIDS) justo
        /// después de su nivel base: 1A, 1AKIDS, 1B, 1BKIDS ... 5C.
        /// </summary>
        internal static (int Numero, string Letra, string Sufijo) ClaveOrden(string nivel)
        {
            Match m = Regex.Match(nivel.Replace(" ", ""), @"^(\d+)([A-Za-z]?)(.*)$");
            if (!m.Success)
                return (int.MaxValue, nivel, "");   // códigos con otro formato, al final

            return (int.Parse(m.Groups[1].Value), m.Groups[2].Value.ToUpperInvariant(), m.Groups[3].Value.ToUpperInvariant());
        }

        private static DataSet EjecutarSP(params SqlParameter[] parametros) =>
            CISOFTDataOperations.Database.DataOperations.ExecuteProcedure(
                CISOFTDataOperations.Database.Connection.NewCiSoft(),
                SP,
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
