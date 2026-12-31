using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Globalization;
using System.Text;
using Microsoft.Data.SqlClient;

namespace CISOFTNEW.Servicios
{
    /// <summary>
    /// Periodo escolar: el lapso en el que se pueden crear grupos, inscribir alumnos y moverlos de grupo.
    /// Solo hay uno activo a la vez.
    /// </summary>
    public class PeriodoEscolar
    {
        public int Id { get; set; }

        /// <summary>En la tabla es INT: solo números (por ejemplo 202601).</summary>
        [Required(ErrorMessage = "Escribe el código del periodo.")]
        [RegularExpression(@"^\d{1,9}$", ErrorMessage = "El código solo puede tener números (máximo 9).")]
        public string? Codigo { get; set; }

        [Required(ErrorMessage = "Escribe la descripción del periodo.")]
        [StringLength(50, ErrorMessage = "Máximo 50 caracteres.")]
        public string? Descripcion { get; set; }

        [Required(ErrorMessage = "Indica la fecha de inicio.")]
        public DateTime? FechaInicio { get; set; }

        [Required(ErrorMessage = "Indica la fecha de fin.")]
        public DateTime? FechaFin { get; set; }

        public bool Activo { get; set; }

        /// <summary>Se cerró con "Cerrar periodo": sus alumnos subieron de nivel y sus grupos quedaron
        /// inactivos y bloqueados. Las evaluaciones se pueden seguir capturando.</summary>
        public DateTime? FechaCierre { get; set; }

        /// <summary>Es el último periodo cerrado y se cerró hoy: todavía se puede deshacer el cierre
        /// (hasta las 11:59 p. m.). Lo calcula el SP con la hora del servidor.</summary>
        public bool PuedeDeshacer { get; set; }

        // ---- Propiedades calculadas (no se guardan) ----
        public string Vigencia => $"{FechaInicio:dd/MM/yyyy} – {FechaFin:dd/MM/yyyy}";

        public bool Cerrado => FechaCierre is not null;

        public string Estado => Activo ? "Activo" : Cerrado ? "Cerrado" : "Inactivo";

        public PeriodoEscolar Clonar() => (PeriodoEscolar)MemberwiseClone();
    }

    /// <summary>Qué le pasa a un alumno con el cierre del periodo.</summary>
    public enum AccionCierre
    {
        /// <summary>Sube al siguiente nivel de su ruta (1A → 1B, 2AKIDS → 2BKIDS) al iniciar el siguiente periodo.</summary>
        Sube,

        /// <summary>Estaba en el último nivel (5C): al cerrar se gradúa, queda inactivo y su nivel aparece como "GRADUADO".</summary>
        Graduado,

        /// <summary>Es KIDS y no hay un nivel KIDS siguiente en el catálogo: se queda igual.</summary>
        SinSiguiente,

        /// <summary>Su nivel no tiene el formato número + letra: no se mueve.</summary>
        SinNivel
    }

    /// <summary>Un alumno en la vista previa del cierre.</summary>
    public record CambioNivel(int AlumnoId, string Alumno, int Inscripciones, string? NivelActual, string? NivelNuevo, AccionCierre Accion);

    /// <summary>
    /// Lo que hará "Iniciar periodo" a partir del último periodo cerrado: grupos que se crean
    /// (activos, con sus alumnos inscritos y ya en el nivel siguiente) y cuántos alumnos se
    /// graduaron al cerrarlo. null = no hay nada que mostrar.
    /// </summary>
    public record GruposSiguientes(string PeriodoOrigen, string DescripcionOrigen, int Grupos, int Alumnos, int? Graduados)
    {
        /// <summary>Inscripciones que pasan a InscriptionHistorical; null = el SP de la base es anterior.</summary>
        public int? AlHistorico { get; init; }

        /// <summary>Alumnos que pasan con calificación perfecta: su inscripción automática lleva "Descuento especial".</summary>
        public List<AlumnoConDescuento> ConDescuento { get; init; } = new();
    }

    /// <summary>Alumno con calificación y asistencia perfectas en el periodo que se cerró.</summary>
    public record AlumnoConDescuento(int Id, string Nombre);

    /// <summary>Lo que hará "Cerrar periodo", calculado sin cambiar nada.</summary>
    public class VistaPreviaCierre
    {
        public int GruposADesactivar { get; init; }

        /// <summary>Grupos con alumnos que suben: se crearán (y los alumnos subirán) al iniciar el siguiente periodo.</summary>
        public int GruposACrear { get; init; }

        public List<CambioNivel> Alumnos { get; init; } = new();

        public int Cuantos(AccionCierre accion) => Alumnos.Count(a => a.Accion == accion);

        public IEnumerable<CambioNivel> De(params AccionCierre[] acciones) => Alumnos.Where(a => acciones.Contains(a.Accion));
    }

    /// <summary>
    /// Punto único de acceso a los periodos escolares para todas las pantallas.
    /// Lee y guarda con el SP dbo.NewCisoft_AcademicPeriods (Sql/NewCisoft_AcademicPeriods.sql).
    /// </summary>
    public class ServicioPeriodosEscolares
    {
        private const string SP = "dbo.NewCisoft_AcademicPeriods";

        // Se carga una vez y se reutiliza en cada búsqueda (la búsqueda corre con cada tecla).
        private List<PeriodoEscolar>? _periodos;

        public IReadOnlyList<string> Estados { get; } = new[] { "Activo", "Inactivo" };

        /// <param name="estado">"" = todos, "Activo" o "Inactivo".</param>
        public List<PeriodoEscolar> Buscar(string texto, string estado)
        {
            _periodos ??= CargarDeBase();

            var q = Normalizar(texto.Trim());
            return _periodos
                .Where(p => q.Length == 0
                         || Normalizar(p.Codigo).Contains(q)
                         || Normalizar(p.Descripcion).Contains(q))
                .Where(p => estado.Length == 0 || p.Activo == (estado == "Activo"))
                .ToList();   // ya vienen ordenados del SP: primero el activo
        }

        /// <summary>
        /// Periodo en el que se pueden crear grupos e inscribir o mover alumnos; null si no hay ninguno.
        /// Para usarse desde las pantallas de grupos e inscripciones.
        /// </summary>
        public PeriodoEscolar? ObtenerPeriodoActivo()
        {
            _periodos ??= CargarDeBase();
            return _periodos.FirstOrDefault(p => p.Activo);
        }

        /// <summary>Obliga a volver a leer de la base en la siguiente búsqueda.</summary>
        public void Recargar() => _periodos = null;

        /// <summary>Días desde la fecha de inicio del periodo en que se pueden registrar alumnos nuevos.</summary>
        public const int DiasInscripcion = 14;

        /// <summary>Último día en que se pueden registrar alumnos nuevos en el periodo (inicio + 13 días).</summary>
        public static DateTime? UltimoDiaInscripcion(PeriodoEscolar periodo) =>
            periodo.FechaInicio?.Date.AddDays(DiasInscripcion - 1);

        /// <summary>
        /// Por qué hoy no se pueden registrar alumnos nuevos, o null si sí se puede: hace falta un
        /// periodo activo y estar dentro de sus primeras 2 semanas. El SP aplica la misma regla.
        /// </summary>
        public string? MotivoSinInscripcion()
        {
            if (ObtenerPeriodoActivo() is not PeriodoEscolar activo)
                return "No hay un periodo escolar activo; no se pueden registrar alumnos nuevos.";

            if (UltimoDiaInscripcion(activo) is DateTime ultimo && DateTime.Today > ultimo)
                return $"Ya pasaron las 2 semanas de inscripción del periodo {activo.Codigo} (último día: {ultimo:dd/MM/yyyy}).";

            return null;
        }

        /// <summary>
        /// Guarda un periodo. Si es nuevo, lo inicia y queda activo; si ya hay uno activo, el SP lo
        /// rechaza (primero hay que cerrarlo). Al iniciarlo se crean, activos, los grupos siguientes
        /// del último periodo cerrado con sus alumnos inscritos, y esos alumnos suben de nivel
        /// (ver <see cref="VistaPreviaGruposSiguientes"/>).
        /// Regresa un mensaje de error, o null si se guardó.
        /// </summary>
        public string? Guardar(PeriodoEscolar periodo)
        {
            if (periodo.FechaFin <= periodo.FechaInicio)
                return "La fecha de fin debe ser posterior a la fecha de inicio.";

            if (!int.TryParse((periodo.Codigo ?? "").Trim(), out int codigo))
                return "El código solo puede tener números.";

            string descripcion = (periodo.Descripcion ?? "").Trim();

            // Al iniciar: alumnos con calificación perfecta (su inscripción automática lleva el tipo 4).
            // Se calcula aquí, con el mismo criterio del reporte "Asistencia y calificación perfecta".
            string? perfectos = null;
            if (periodo.Id == 0)
            {
                try
                {
                    perfectos = string.Join(",", AlumnosConDescuento(LeerGruposSiguientes()).Select(a => a.Id));
                }
                catch (Exception ex)
                {
                    return $"No se pudo revisar quién tuvo calificación perfecta; no se inició el periodo. {ex.Message}";
                }
            }

            try
            {
                EjecutarSP(
                    new SqlParameter("@Option", SqlDbType.VarChar, 10) { Value = periodo.Id == 0 ? "INSERT" : "UPDATE" },
                    new SqlParameter("@PeriodId", SqlDbType.Int) { Value = periodo.Id },
                    new SqlParameter("@PeriodCode", SqlDbType.Int) { Value = codigo },
                    new SqlParameter("@PeriodDescription", SqlDbType.VarChar, 50) { Value = descripcion },
                    new SqlParameter("@StartDate", SqlDbType.Date) { Value = periodo.FechaInicio!.Value.Date },
                    new SqlParameter("@EndDate", SqlDbType.Date) { Value = periodo.FechaFin!.Value.Date },
                    new SqlParameter("@UserId", SqlDbType.Int) { Value = (object?)SesionActual.Usuario?.UserId ?? DBNull.Value },
                    new SqlParameter("@PerfectStudentIds", SqlDbType.VarChar, -1) { Value = (object?)perfectos ?? DBNull.Value });
            }
            catch (SqlException ex)
            {
                // Los RAISERROR del SP llegan aquí con su mensaje, por ejemplo
                // "Ya existe un periodo con el código 202601."
                return ex.Message;
            }

            Recargar();
            return null;
        }

        /// <summary>
        /// Baja lógica: guarda la fecha y el usuario que eliminó. Regresa un mensaje de error, o null si se eliminó.
        /// </summary>
        public string? Eliminar(PeriodoEscolar periodo)
        {
            if (SesionActual.Usuario is null)
                return "No se encontró el usuario de la sesión. Vuelve a iniciar sesión.";

            try
            {
                EjecutarSP(
                    new SqlParameter("@Option", SqlDbType.VarChar, 10) { Value = "DELETE" },
                    new SqlParameter("@PeriodId", SqlDbType.Int) { Value = periodo.Id },
                    new SqlParameter("@RemovedUserId", SqlDbType.Int) { Value = SesionActual.Usuario.UserId });
            }
            catch (SqlException ex)
            {
                return ex.Message;
            }

            Recargar();
            return null;
        }

        /// <summary>Calcula lo que hará <see cref="Cerrar"/> sin cambiar nada en la base.</summary>
        public VistaPreviaCierre VistaPrevia(PeriodoEscolar periodo)
        {
            DataSet ds = EjecutarSP(
                new SqlParameter("@Option", SqlDbType.VarChar, 10) { Value = "PREVIEW" },
                new SqlParameter("@PeriodId", SqlDbType.Int) { Value = periodo.Id });

            return new VistaPreviaCierre
            {
                GruposADesactivar = Convert.ToInt32(ds.Tables[0].Rows[0]["GroupsToDeactivate"]),
                GruposACrear = Convert.ToInt32(ds.Tables[0].Rows[0]["GroupsToCreate"]),
                Alumnos = ds.Tables[1].Rows
                    .Cast<DataRow>()
                    .Select(r => new CambioNivel(
                        Convert.ToInt32(r["StudentId"]),
                        Convert.ToString(r["StudentName"]) ?? "",
                        Convert.ToInt32(r["Inscriptions"]),
                        r["LevelCode"] as string,
                        r["NewLevelCode"] as string,
                        Convert.ToString(r["Action"]) switch
                        {
                            "SUBE" => AccionCierre.Sube,
                            "GRADUADO" => AccionCierre.Graduado,
                            "SIN_SIGUIENTE" => AccionCierre.SinSiguiente,
                            _ => AccionCierre.SinNivel
                        }))
                    .ToList()
            };
        }

        /// <summary>
        /// Grupos que se crearán al iniciar un periodo nuevo, calculados sin cambiar nada, y
        /// graduados del último cierre; null si no hay grupos ni graduados.
        /// </summary>
        public GruposSiguientes? VistaPreviaGruposSiguientes()
        {
            DataSet ds = LeerGruposSiguientes();

            if (ds == null || ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0)
                return null;

            DataRow r = ds.Tables[0].Rows[0];
            var grupos = new GruposSiguientes(
                Convert.ToString(r["PeriodCode"]) ?? "",
                Convert.ToString(r["PeriodDescription"])?.Trim() ?? "",
                Convert.ToInt32(r["Groups"]),
                Convert.ToInt32(r["Students"]),
                // null = el SP de la base es anterior y no regresa este dato
                r.Table.Columns.Contains("Graduated") ? Convert.ToInt32(r["Graduated"]) : null)
            {
                AlHistorico = r.Table.Columns.Contains("InscriptionsToArchive") ? Convert.ToInt32(r["InscriptionsToArchive"]) : null,
                ConDescuento = AlumnosConDescuento(ds)
            };

            return grupos.Grupos == 0 && (grupos.Graduados ?? 0) == 0 && (grupos.AlHistorico ?? 0) == 0 ? null : grupos;
        }

        /// <summary>Opción NEXTGROUPS: resumen del periodo de origen y candidatos a "Descuento especial".</summary>
        private static DataSet LeerGruposSiguientes() =>
            EjecutarSP(new SqlParameter("@Option", SqlDbType.VarChar, 10) { Value = "NEXTGROUPS" });

        /// <summary>
        /// De los candidatos de NEXTGROUPS (alumnos que pasan y cuyo grupo de origen se marcó como
        /// evaluado), los que tuvieron calificación y asistencia perfectas: 100 % en todas las columnas,
        /// incluida la asistencia (<see cref="CalificacionesGrupo.CalificacionPerfecta"/>). A un alumno
        /// con calificaciones sin capturar no le toca.
        /// </summary>
        private static List<AlumnoConDescuento> AlumnosConDescuento(DataSet ds)
        {
            var lista = new List<AlumnoConDescuento>();

            // Un SP anterior no regresa el segundo resultado
            if (ds == null || ds.Tables.Count < 2)
                return lista;

            var evaluaciones = new ServicioEvaluaciones();

            foreach (var grupo in ds.Tables[1].Rows.Cast<DataRow>()
                         .GroupBy(r => Convert.ToInt32(r["SourceGroupId"]),
                                  r => Convert.ToInt32(r["StudentId"])))
            {
                var candidatos = grupo.ToHashSet();
                CalificacionesGrupo calificaciones = evaluaciones.Calificaciones(grupo.Key);

                lista.AddRange(calificaciones.Alumnos
                    .Where(a => candidatos.Contains(a.Alumno.Id) && calificaciones.CalificacionPerfecta(a))
                    .Select(a => new AlumnoConDescuento(a.Alumno.Id, a.Alumno.Nombre)));
            }

            return lista
                .GroupBy(a => a.Id)
                .Select(g => g.First())
                .OrderBy(a => a.Nombre, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
        }

        /// <summary>
        /// Cierra el periodo activo: desactiva sus grupos y gradúa a los de 5C; los demás alumnos
        /// conservan su nivel. Desde ese momento ya no se inscriben alumnos ni se cambian o eliminan
        /// sus grupos (las evaluaciones sí se siguen capturando). Los grupos siguientes se crean, y
        /// los alumnos suben de nivel, al iniciar el próximo periodo. Se puede deshacer el mismo día
        /// con <see cref="Deshacer"/>.
        /// Regresa un mensaje de error, o null si se cerró.
        /// </summary>
        public string? Cerrar(PeriodoEscolar periodo)
        {
            if (SesionActual.Usuario is null)
                return "No se encontró el usuario de la sesión. Vuelve a iniciar sesión.";

            try
            {
                EjecutarSP(
                    new SqlParameter("@Option", SqlDbType.VarChar, 10) { Value = "CLOSE" },
                    new SqlParameter("@PeriodId", SqlDbType.Int) { Value = periodo.Id },
                    new SqlParameter("@UserId", SqlDbType.Int) { Value = SesionActual.Usuario.UserId });
            }
            catch (SqlException ex)
            {
                return ex.Message;
            }

            Recargar();
            return null;
        }

        /// <summary>
        /// Deshace el cierre del periodo (solo el último cerrado, solo el mismo día y solo si todavía
        /// no se inicia otro periodo): los graduados de ese cierre dejan de estarlo, sus grupos se
        /// reactivan y el periodo queda activo otra vez.
        /// Regresa un mensaje de error, o null si se deshizo; en <paramref name="resumen"/>, lo que se hizo.
        /// </summary>
        public string? Deshacer(PeriodoEscolar periodo, out string resumen)
        {
            resumen = "";

            if (SesionActual.Usuario is null)
                return "No se encontró el usuario de la sesión. Vuelve a iniciar sesión.";

            DataSet ds;

            try
            {
                ds = EjecutarSP(
                    new SqlParameter("@Option", SqlDbType.VarChar, 10) { Value = "UNDO" },
                    new SqlParameter("@PeriodId", SqlDbType.Int) { Value = periodo.Id },
                    new SqlParameter("@UserId", SqlDbType.Int) { Value = SesionActual.Usuario.UserId });
            }
            catch (SqlException ex)
            {
                // Por ejemplo "Ya se inició el periodo 202602; el cierre ya no se puede deshacer."
                return ex.Message;
            }

            Recargar();

            if (ds is { Tables.Count: > 0 } && ds.Tables[0].Rows.Count > 0)
            {
                DataRow r = ds.Tables[0].Rows[0];
                int alumnos = Convert.ToInt32(r["StudentsRestored"]);
                int grupos = Convert.ToInt32(r["GroupsReactivated"]);

                // resumen = $"Se deshizo el cierre de {periodo.Codigo}: " +
                //           $"{grupos} {(grupos == 1 ? "grupo se reactivó" : "grupos se reactivaron")} y " +
                //           $"{alumnos} {(alumnos == 1 ? "alumno dejó" : "alumnos dejaron")} de estar graduados.";
            }

            return null;
        }

        /// <summary>
        /// Desde el día 15 después del inicio del periodo activo saca de su grupo a los alumnos que no
        /// se inscribieron (siguen solo con la inscripción automática en Status 0): quedan sin grupo,
        /// inactivos y con el nivel del grupo que cursaron. Se llama al abrir la app; si todavía no
        /// pasan los 15 días o no hay nadie, no cambia nada. Regresa cuántos alumnos sacó.
        /// </summary>
        public static int SacarNoInscritos()
        {
            DataSet ds = EjecutarSP(
                new SqlParameter("@Option", SqlDbType.VarChar, 10) { Value = "EXPIRE" });

            return ds != null && ds.Tables.Count > 0 && ds.Tables[0].Rows.Count > 0
                ? Convert.ToInt32(ds.Tables[0].Rows[0]["StudentsRemoved"])
                : 0;
        }

        private static List<PeriodoEscolar> CargarDeBase()
        {
            DataSet ds = EjecutarSP(
                new SqlParameter("@Option", SqlDbType.VarChar, 10) { Value = "LIST" });

            var lista = new List<PeriodoEscolar>();

            if (ds == null || ds.Tables.Count == 0)
                return lista;

            // La columna llega cuando ya se ejecutó la versión de Sql/NewCisoft_AcademicPeriods.sql con UNDO
            bool conDeshacer = ds.Tables[0].Columns.Contains("CanUndo");

            foreach (DataRow r in ds.Tables[0].Rows)
            {
                lista.Add(new PeriodoEscolar
                {
                    Id = Convert.ToInt32(r["PeriodId"]),
                    Codigo = Convert.ToString(r["PeriodCode"])?.Trim(),
                    Descripcion = Convert.ToString(r["PeriodDescription"])?.Trim(),
                    FechaInicio = Convert.ToDateTime(r["StartDate"]),
                    FechaFin = Convert.ToDateTime(r["EndDate"]),
                    Activo = Convert.ToBoolean(r["IsActive"]),
                    FechaCierre = r["ClosedDate"] is DBNull ? null : Convert.ToDateTime(r["ClosedDate"]),
                    PuedeDeshacer = conDeshacer && Convert.ToBoolean(r["CanUndo"])
                });
            }

            return lista;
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
