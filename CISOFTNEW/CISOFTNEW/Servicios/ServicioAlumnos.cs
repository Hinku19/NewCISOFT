using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text;
using System.Data;
using Microsoft.Data.SqlClient;

namespace CISOFTNEW.Servicios
{
    /// <summary>Datos de un alumno. Las anotaciones [Required], [RegularExpression], etc.
    /// son las reglas de validación que usa el formulario automáticamente.</summary>
    public class Alumno
    {
        public string? Matricula { get; set; }
        public string? NoClienteStg { get; set; }

        [Required(ErrorMessage = "Escribe el primer nombre.")]
        public string? PrimerNombre { get; set; }

        public string? SegundoNombre { get; set; }

        [Required(ErrorMessage = "Escribe el apellido paterno.")]
        public string? ApellidoPaterno { get; set; }

        public string? ApellidoMaterno { get; set; }

        //NO ES REQUIERED PORQUE NO ES OBLIGATORIO
        [StringLength(30, ErrorMessage = "Máximo 30 caracteres. ")]
        public string? Apodo{get;set;}

        [Required(ErrorMessage = "Selecciona una opción.")]
        public string? Sexo { get; set; }

        [Required(ErrorMessage = "Indica la fecha de nacimiento.")]
        public DateTime? FechaNacimiento { get; set; }

        [Required(ErrorMessage = "Escribe la CURP.")]
        [RegularExpression(@"(?i)^[A-Z]{4}\d{6}[HM][A-Z]{5}[A-Z0-9]\d$", ErrorMessage = "La CURP no tiene un formato válido (18 caracteres).")]
        public string? Curp { get; set; }

        /// <summary>Nombre del tipo de sangre (p. ej. "O+"), tomado del catálogo de tipos de sangre.</summary>
        public string? TipoSangre { get; set; }

        [Required(ErrorMessage = "Escribe el correo electrónico.")]
        [EmailAddress(ErrorMessage = "El correo no tiene un formato válido.")]
        public string? Email { get; set; }

        [RegularExpression(@"^[\d\s]{10,14}$", ErrorMessage = "Escribe 10 dígitos.")]
        public string? Telefono { get; set; }

        [RegularExpression(@"^[\d\s]{10,14}$", ErrorMessage = "Escribe 10 dígitos.")]
        public string? Celular { get; set; }

        [Required(ErrorMessage = "Escribe la calle.")]
        public string? Calle { get; set; }

        [Required(ErrorMessage = "Escribe el número exterior.")]
        public string? NoExterior { get; set; }

        public string? NoInterior { get; set; }

        [Required(ErrorMessage = "Escribe el código postal.")]
        [RegularExpression(@"^\d{5}$", ErrorMessage = "El código postal debe tener 5 dígitos.")]
        public string? CodigoPostal { get; set; }

        [Required(ErrorMessage = "Escribe la colonia.")]
        public string? Colonia { get; set; }

        [Required(ErrorMessage = "Escribe la ciudad.")]
        public string? Ciudad { get; set; }

        /// <summary>Tipo de inscripción. Solo lectura: lo asignará el módulo de Inscripciones.</summary>
        public string? Tipo { get; set; }

        /// <summary>Grupo de su inscripción más reciente, si está vigente; null = sin grupo (también
        /// si esa inscripción está cancelada o transferida). Solo lectura: se cambia desde Grupos.</summary>
        public string? Grupo { get; set; }

        /// <summary>Código y descripción del periodo de ese grupo vigente (solo en el detalle).</summary>
        public string? Periodo { get; set; }
        public string? DescripcionPeriodo { get; set; }

        /// <summary>false = dado de baja: no debe tomarse en cuenta en los demás procesos del sistema.</summary>
        public bool Activo { get; set; } = true;

        public int? BloodTypeId {get;set;}

        /// <summary>Alergia del catálogo de alergias; null = ninguna.</summary>
        public int? AllergiesId {get;set;}

        /// <summary>Nivel que le toca (Students.LevelId). Solo lo cambian "Iniciar periodo"
        /// y el "Mover" de la pantalla de Grupos.</summary>
        public int? LevelId { get; set; }

        /// <summary>Condición médica en caso de emergencia (Students.MedicalCondition); null = ninguna.</summary>
        [StringLength(200, ErrorMessage = "Máximo 200 caracteres.")]
        public string? Condicion {get; set;}

        /// <summary>Código del nivel del grupo vigente, por ejemplo "1A" o "2AKIDS", o "GRADUADO" si ya
        /// terminó 5C. Solo lectura.</summary>
        public string? Nivel { get; set; }

        /// <summary>Cuándo terminó el último nivel (5C) al cerrar un periodo; null si no se ha graduado.</summary>
        public DateTime? FechaGraduacion { get; set; }

        public bool Graduado => FechaGraduacion is not null;


        // ---- Propiedades calculadas (no se guardan) ----
        public string NombreCompleto =>
            string.Join(" ", new[] { PrimerNombre, SegundoNombre, ApellidoPaterno, ApellidoMaterno }.Where(s => !string.IsNullOrWhiteSpace(s)));

        public string Iniciales =>
            $"{Primera(PrimerNombre)}{Primera(ApellidoPaterno)}".ToUpperInvariant();

        public Alumno Clonar() => (Alumno)MemberwiseClone();

        private static string Primera(string? s) => string.IsNullOrEmpty(s) ? "" : s[..1];
    }

  
    /// <summary>Opción de un catálogo que puede estar desactivado (alergia o nivel).</summary>
    public record OpcionConEstado(int Id, string Texto, bool Activo);

    /// <summary>Un renglón del historial del alumno: en qué grupo estuvo en cada periodo.</summary>
    public record PeriodoCursado(string? Periodo, string? DescripcionPeriodo, string? Grupo, string? Nivel, string? Maestro, DateTime? Fecha);

    /// <summary>
    /// Un renglón del Kardex: un grupo en el que estuvo el alumno (inscripción vigente). Lo arma la
    /// pantalla Pantallas/ReporteKardex.razor con el historial (<see cref="ServicioAlumnos.Historial"/>),
    /// los grupos de cada periodo (<see cref="ServicioGrupos.GruposDelPeriodo"/>) y el promedio
    /// (<see cref="ServicioEvaluaciones"/>).
    /// </summary>
    /// <param name="GrupoId">null = no se encontró el grupo (eliminado, o dos grupos con el mismo nombre en el periodo).</param>
    public record RenglonKardex(
        int? GrupoId,
        int? CodigoGrupo,
        string? Grupo,
        string? Periodo,
        string? DescripcionPeriodo,
        string? Nivel,
        string? Maestro,
        DateTime? HoraInicio,
        DateTime? HoraFin,
        string? Salon,
        DateTime? FechaInscripcion)
    {
        /// <summary>Promedio final del alumno en el grupo; null = sin evaluación o sin calificaciones.</summary>
        public decimal? Promedio { get; init; }

        /// <summary>false = promedio parcial (le faltan calificaciones).</summary>
        public bool PromedioCompleto { get; init; }
    }

    /// <summary>Lo que dicen los catálogos SAT de un código postal: su ciudad (municipio) y sus colonias.</summary>
    public record DireccionCodigoPostal(string? Ciudad, List<string> Colonias)
    {
        public bool Encontrado => Ciudad is not null || Colonias.Count > 0;
    }

    /// <summary>Un renglón del reporte "Información de alumnos" (SP: PERIODINFO).</summary>
    public record InfoAlumno(
        string Matricula,
        string Nombre,
        string? Telefono,
        string? Direccion,
        string? Colonia,
        string? Ciudad,
        string? Estado,
        string? Correo,
        string? TipoSangre,
        string? Alergia);

      public class ServicioAlumnos
    {
        private const string SP_ALUMNOS = "NewCisoft_StudentData";

        private List<Alumno> _alumnos = new(); //Aqui guardamos la variable dentro del objeto lista de alumnos

        /// <summary>Aviso de éxito que deja el formulario al guardar ("JUAN PÉREZ ha sido registrado…").
        /// La lista de alumnos lo muestra una vez y lo borra (ver TomarAviso).</summary>
        public string? AvisoPendiente { get; set; }

        /// <summary>Regresa el aviso pendiente y lo borra, para que no se vuelva a mostrar.</summary>
        public string? TomarAviso()
        {
            string? aviso = AvisoPendiente;
            AvisoPendiente = null;
            return aviso;
        }

        // TODO: después se llenan desde los catálogos

        //*EL COMBO DE LOS TIPOS SE DESPLIEGA DE ESTA MANERA!!! 
        private Dictionary<string, int> _tiposPorNombre =new();
       public IReadOnlyList<string> Tipos => _tiposPorNombre.Keys.ToList();
        public IReadOnlyList<string> Grupos => _alumnos.Select(a =>a.Grupo)
            .Where(g=> !string.IsNullOrWhiteSpace(g))
            .Distinct()
            .OrderBy(g => g)
            .ToList()!;
        
                /// <summary>Carga el catálogo de tipos de alumno (SP: TYPES).</summary>
        private void CargarTipos()
        {
            DataSet ds = CISOFTDataOperations.Database.DataOperations.ExecuteProcedure(
                CISOFTDataOperations.Database.Connection.NewCiSoft(),
                SP_ALUMNOS,
                P("@Option", "TYPES"));

            _tiposPorNombre = new Dictionary<string, int>();

            if (ds == null || ds.Tables.Count == 0)
                return;

            foreach (DataRow r in ds.Tables[0].Rows)
            {
                string? nombre = Texto(r, "StudentType");
                if (!string.IsNullOrEmpty(nombre) && !_tiposPorNombre.ContainsKey(nombre))
                    _tiposPorNombre.Add(nombre, Convert.ToInt32(r["StudentTypeId"]));
            }
        }

        /// <summary>Trae la lista general desde la base (SP: LIST).</summary>
        public void CargarAlumnos()
        {

            CargarTipos();

            DataSet ds = CISOFTDataOperations.Database.DataOperations.ExecuteProcedure(
                CISOFTDataOperations.Database.Connection.NewCiSoft(),
                SP_ALUMNOS,
                new SqlParameter("@Option", SqlDbType.VarChar, 10) { Value = "LIST" });

            _alumnos = new List<Alumno>();

            if (ds == null || ds.Tables.Count == 0)
                return;

            foreach (DataRow r in ds.Tables[0].Rows)
            {
                _alumnos.Add(new Alumno
                {
                    Matricula       = Texto(r, "StudentId"),
                    PrimerNombre    = Texto(r, "FirstName"),
                    ApellidoPaterno = Texto(r, "PaternalSurname"),
                    ApellidoMaterno = Texto(r, "MaternalSurname"),
                    Curp            = Texto(r, "CURP"),
                    // Email           = Texto(r, "Email"),
                    Grupo = Texto(r, "GroupName"),
                    
                    Tipo            = Texto(r,"StudentType"),
                    Celular         = Texto(r, "PersonalPhone"),
                    Activo          = r["IsActive"] != DBNull.Value && Convert.ToBoolean(r["IsActive"])
                });
            }
        }

        /// <param name="estado">"" = todos, "Activo" o "Inactivo".</param>
        public List<Alumno> Buscar(string texto, string tipo, string grupo, string estado = "")
        {
            var q = Normalizar(texto.Trim()); //NORMALIZA EL TEXTO PARA EVITAR ERRORES CON .TRIM()
            return _alumnos
                .Where(a => q.Length == 0 || new[] { a.NombreCompleto, a.Matricula, a.Curp, a.Email, a.Apodo }
                                             .Any(c => Normalizar(c).Contains(q)))
                .Where(a => tipo.Length == 0 || a.Tipo == tipo)
                .Where(a => grupo.Length == 0 || a.Grupo == grupo)
                .Where(a => estado.Length == 0 || a.Activo == (estado == "Activo"))
                .OrderBy(a => a.ApellidoPaterno).ThenBy(a => a.PrimerNombre)
                .ToList();
        }

        /// <summary>Trae el detalle completo de un alumno (SP: SELECT).</summary>
        public Alumno? ObtenerPorMatricula(string matricula)
        {
            if (!int.TryParse(matricula, out int studentId))
                return null;

            DataSet ds = CISOFTDataOperations.Database.DataOperations.ExecuteProcedure(
                CISOFTDataOperations.Database.Connection.NewCiSoft(),
                SP_ALUMNOS,
                new SqlParameter("@Option", SqlDbType.VarChar, 10) { Value = "SELECT" },
                new SqlParameter("@StudentId", SqlDbType.Int) { Value = studentId });

            if (ds == null || ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0)
                return null;

            DataRow r = ds.Tables[0].Rows[0];
            string sexo = (Texto(r, "Sex") ?? "").ToUpperInvariant();

            // La columna llega cuando ya se ejecutó Sql/AgregarGraduadosYGruposSiguientes.sql
            DateTime? graduacion = r.Table.Columns.Contains("GraduatedDate") && r["GraduatedDate"] != DBNull.Value
                ? Convert.ToDateTime(r["GraduatedDate"])
                : null;

            return new Alumno
            {
                Matricula       = Texto(r, "StudentId"),
                NoClienteStg    = Texto(r, "ClientId"),
                PrimerNombre    = Texto(r, "FirstName"),
                SegundoNombre   = Texto(r, "SecondName"),
                ApellidoPaterno = Texto(r, "PaternalSurname"),
                ApellidoMaterno = Texto(r, "MaternalSurname"),
                Sexo            = sexo == "M" ? "Masculino" : sexo == "F" ? "Femenino" : null,
                FechaNacimiento = r["BirthDate"] == DBNull.Value ? null : Convert.ToDateTime(r["BirthDate"]),
                Curp            = Texto(r, "CURP"),
                Email           = Texto(r, "Email"),
                Celular         = Texto(r, "PersonalPhone"),
                Telefono        = Texto(r, "EmergencyPhone"),
                Calle           = Texto(r, "Address"),
                NoExterior      = Texto(r, "ExtNumber"),
                NoInterior      = Texto(r, "IntNumber"),
                CodigoPostal    = Texto(r, "SatcCodigoPostal"),
                Colonia         = Texto(r, "Neighborhood"),
                Ciudad          = Texto(r, "City"),
                Tipo            = Texto(r, "StudentType"),
                Grupo           = Texto(r, "GroupName"),
                // Las columnas llegan cuando ya se ejecutó la versión de Sql/NewCisoft_StudentData.sql con PeriodCode
                Periodo            = r.Table.Columns.Contains("PeriodCode") ? Texto(r, "PeriodCode") : null,
                DescripcionPeriodo = r.Table.Columns.Contains("PeriodDescription") ? Texto(r, "PeriodDescription") : null,
                BloodTypeId     =Entero(r,"BloodTypeId"),
                AllergiesId = Entero(r, "AllergiesId"),
                // Llega cuando ya se ejecutó la versión de Sql/NewCisoft_StudentData.sql con MedicalCondition
                Condicion   = r.Table.Columns.Contains("MedicalCondition") ? Texto(r, "MedicalCondition") : null,
                LevelId         = Entero(r, "LevelId"),
                Nivel           = graduacion is null ? Texto(r, "LevelCode") : "GRADUADO",
                FechaGraduacion = graduacion,
                Activo         = r["IsActive"] != DBNull.Value && Convert.ToBoolean(r["IsActive"])
            };
        }

        /// <summary>Periodos y grupos en los que ha estado el alumno, del más reciente al más antiguo (SP: HISTORY).</summary>
        public List<PeriodoCursado> Historial(string matricula)
        {
            if (!int.TryParse(matricula, out int studentId))
                return new();

            DataSet ds = CISOFTDataOperations.Database.DataOperations.ExecuteProcedure(
                CISOFTDataOperations.Database.Connection.NewCiSoft(),
                SP_ALUMNOS,
                new SqlParameter("@Option", SqlDbType.VarChar, 10) { Value = "HISTORY" },
                new SqlParameter("@StudentId", SqlDbType.Int) { Value = studentId });

            if (ds == null || ds.Tables.Count == 0)
                return new();

            return ds.Tables[0].Rows
                .Cast<DataRow>()
                .Select(r => new PeriodoCursado(
                    Texto(r, "PeriodCode"),
                    Texto(r, "PeriodDescription"),
                    Texto(r, "GroupName"),
                    Texto(r, "LevelCode"),
                    Texto(r, "TeacherName"),
                    r["InscriptionDate"] == DBNull.Value ? null : Convert.ToDateTime(r["InscriptionDate"])))
                .ToList();
        }

        /// <summary>Datos de contacto de los alumnos inscritos en un periodo (SP: PERIODINFO).</summary>
        public List<InfoAlumno> InformacionDelPeriodo(int periodoId)
        {
            DataSet ds = CISOFTDataOperations.Database.DataOperations.ExecuteProcedure(
                CISOFTDataOperations.Database.Connection.NewCiSoft(),
                SP_ALUMNOS,
                new SqlParameter("@Option", SqlDbType.VarChar, 10) { Value = "PERIODINFO" },
                new SqlParameter("@PeriodId", SqlDbType.Int) { Value = periodoId });

            if (ds == null || ds.Tables.Count == 0)
                return new();

            // El orden (apellidos, nombre) ya viene del SP
            return ds.Tables[0].Rows
                .Cast<DataRow>()
                .Select(r => new InfoAlumno(
                    Texto(r, "StudentId") ?? "",
                    Texto(r, "StudentName") ?? "",
                    Texto(r, "PersonalPhone"),
                    Domicilio(Texto(r, "Address"), Texto(r, "ExtNumber"), Texto(r, "IntNumber")),
                    Texto(r, "Neighborhood"),
                    Texto(r, "City"),
                    Texto(r, "StateName"),
                    Texto(r, "Email"),
                    Texto(r, "BloodType"),
                    Texto(r, "Allergy")))
                .ToList();
        }

        // "JUAREZ" + "123" + "4" -> "JUAREZ #123 INT. 4"
        private static string? Domicilio(string? calle, string? ext, string? interior)
        {
            var partes = new List<string>();
            if (!string.IsNullOrWhiteSpace(calle))    partes.Add(calle);
            if (!string.IsNullOrWhiteSpace(ext))      partes.Add("#" + ext);
            if (!string.IsNullOrWhiteSpace(interior)) partes.Add("INT. " + interior);
            return partes.Count == 0 ? null : string.Join(" ", partes);
        }

        /// <summary>
        /// Alergias y niveles no eliminados, activos e inactivos (SP: CATALOGS).
        /// Se lee cada vez: el catálogo de alergias se puede cambiar desde su pantalla.
        /// </summary>
        public (List<OpcionConEstado> Alergias, List<OpcionConEstado> Niveles) Catalogos()
        {
            DataSet ds = CISOFTDataOperations.Database.DataOperations.ExecuteProcedure(
                CISOFTDataOperations.Database.Connection.NewCiSoft(),
                SP_ALUMNOS,
                new SqlParameter("@Option", SqlDbType.VarChar, 10) { Value = "CATALOGS" });

            var alergias = ds.Tables[0].Rows
                .Cast<DataRow>()
                .Select(r =>
                {
                    string tipo = Texto(r, "AllergiesType") ?? "";
                    string? detalle = Texto(r, "AllergiesDescription");
                    // "Cacahuate" se repite en la descripción: solo se agrega si dice algo más
                    string texto = string.IsNullOrEmpty(detalle) || detalle.Equals(tipo, StringComparison.OrdinalIgnoreCase)
                        ? tipo
                        : $"{tipo} — {detalle}";
                    return new OpcionConEstado(Convert.ToInt32(r["AllergiesId"]), texto, Convert.ToBoolean(r["IsActive"]));
                })
                .ToList();

            var niveles = ds.Tables[1].Rows
                .Cast<DataRow>()
                .Select(r => new OpcionConEstado(Convert.ToInt32(r["LevelId"]), Texto(r, "LevelCode") ?? "", Convert.ToBoolean(r["IsActive"])))
                .OrderBy(n => ServicioGrupos.ClaveOrden(n.Texto))
                .ToList();

            return (alergias, niveles);
        }

        /// <summary>TEMPORAL: guarda solo en memoria. Se conecta al SP con INSERT / UPDATE.</summary>
              /// <summary>Alta o edición (SP: INSERT / UPDATE).
        /// Regresa un mensaje de error, o null si se guardó.</summary>
        public string? Guardar(Alumno a)
        {
            bool esNuevo = string.IsNullOrEmpty(a.Matricula);

            // Tipo de inscripción, nivel y grupo no se mandan: en el formulario son
            // de solo lectura. Al dar de alta quedan vacíos (NULL) y en la edición el SP no los toca.
            var parametros = new[]
            {
                P("@Option",           esNuevo ? "INSERT" : "UPDATE"),
                P("@StudentId",        esNuevo ? null : (object)int.Parse(a.Matricula!)),
                // Todo el texto se guarda en MAYÚSCULAS, menos el correo
                P("@FirstName",        Mayus(a.PrimerNombre)),
                P("@SecondName",       Mayus(a.SegundoNombre)),
                P("@PaternalSurname",  Mayus(a.ApellidoPaterno)),
                P("@MaternalSurname",  Mayus(a.ApellidoMaterno)),
                P("@BirthDate",        a.FechaNacimiento?.Date),
                P("@Sex",              a.Sexo == "Masculino" ? "M" : a.Sexo == "Femenino" ? "F" : null),
                P("@CURP",             Mayus(a.Curp)),
                P("@Email",            Limpio(a.Email)),
                P("@PersonalPhone",    SoloDigitos(a.Celular)),
                P("@EmergencyPhone",   SoloDigitos(a.Telefono)),
                P("@Address",          Mayus(a.Calle)),
                P("@ExtNumber",        Mayus(a.NoExterior)),
                P("@IntNumber",        Mayus(a.NoInterior)),
                P("@Neighborhood",     Mayus(a.Colonia)),
                P("@SatcCodigoPostal", int.TryParse(a.CodigoPostal, out int cp) ? cp : null),
                P("@City",             Mayus(a.Ciudad)),
                P("@AllergiesId",      a.AllergiesId),
                P("@BloodTypeId",      a.BloodTypeId),
                P("@MedicalCondition", Limpio(a.Condicion)),
                P("@IsActive",         a.Activo),
                // No. cliente STG (no es la matrícula). En UPDATE, NULL conserva el que ya tenía.
                P("@ClientId",         int.TryParse(a.NoClienteStg, out int clienteStg) ? (object)clienteStg : null)
            };

            try
            {
                DataSet ds = CISOFTDataOperations.Database.DataOperations.ExecuteProcedure(
                    CISOFTDataOperations.Database.Connection.NewCiSoft(),
                    SP_ALUMNOS,
                    parametros);

                if (esNuevo)
                {
                    a.Matricula = Convert.ToString(ds.Tables[0].Rows[0]["StudentId"]);
                }
                else if (Convert.ToInt32(ds.Tables[0].Rows[0]["RowsAffected"]) == 0)
                {
                    return "No se encontró el alumno en la base de datos.";
                }

                return null;
            }
            catch (SqlException ex)
            {
                return "No se pudo guardar: " + ex.Message;
            }
        }
        // ================= Código postal (catálogos SAT) =================

        /// <summary>
        /// Ciudad (municipio) y colonias de un código postal, de los catálogos SAT
        /// (SAT_CodigoPostal, SAT_Municipio y SAT_Colonia). Todo en mayúsculas.
        /// Si el código no tiene 5 dígitos o no existe, regresa un resultado vacío.
        /// </summary>
        public DireccionCodigoPostal BuscarCodigoPostal(string? codigoPostal)
        {
            var vacio = new DireccionCodigoPostal(null, new List<string>());

            string cp = (codigoPostal ?? "").Trim();
            if (cp.Length != 5 || !cp.All(char.IsDigit))
                return vacio;

            // SAT_CodigoPostal.Municipio es la clave del municipio (como c_Municipio del SAT); su nombre
            // está en SAT_Municipio. Se busca con su estado: la clave de municipio se repite entre estados
            const string sql = @"
                SELECT DISTINCT LTRIM(RTRIM(SC.NombreDelAsentamiento)) AS Colonia
                FROM dbo.SAT_Colonia SC
                WHERE SC.SATcCodigoPostal = @CodigoPostal
                ORDER BY Colonia;

                SELECT TOP 1 LTRIM(RTRIM(SM.Descripcion)) AS Ciudad
                FROM dbo.SAT_CodigoPostal CP
                INNER JOIN dbo.SAT_Municipio SM
                        ON SM.SATcMunicipio = CP.Municipio
                       AND SM.SATcEstado = CP.SATcEstado
                WHERE CP.SATcCodigoPostal = @CodigoPostal;";

            var ds = new DataSet();

            using (SqlConnection conexion = CISOFTDataOperations.Database.Connection.NewCiSoft())
            using (var comando = new SqlCommand(sql, conexion))
            using (var adaptador = new SqlDataAdapter(comando))
            {
                comando.Parameters.Add("@CodigoPostal", SqlDbType.Int).Value = int.Parse(cp);
                adaptador.Fill(ds);
            }

            var colonias = ds.Tables[0].Rows
                .Cast<DataRow>()
                .Select(r => Texto(r, "Colonia")?.ToUpperInvariant())
                .Where(c => !string.IsNullOrEmpty(c))
                .Distinct()
                .ToList();

            string? ciudad = ds.Tables.Count > 1 && ds.Tables[1].Rows.Count > 0
                ? Texto(ds.Tables[1].Rows[0], "Ciudad")?.ToUpperInvariant()
                : null;

            return new DireccionCodigoPostal(ciudad, colonias!);
        }

        // ================= Avisos al guardar =================

        /// <summary>
        /// Nombres de los campos que cambiaron entre el alumno como se abrió y como se va a guardar.
        /// Se comparan ya "limpios" (sin espacios de más, mayúsculas, solo dígitos en teléfonos),
        /// para no avisar de un cambio que en la base queda igual.
        /// </summary>
        public static List<string> CamposModificados(Alumno antes, Alumno despues)
        {
            var campos = new List<string>();

            void Revisar(string nombre, object? a, object? b)
            {
                if (!Equals(a, b))
                    campos.Add(nombre);
            }

            Revisar("No. cliente STG",      Limpio(antes.NoClienteStg),         Limpio(despues.NoClienteStg));
            Revisar("Primer nombre",        Mayus(antes.PrimerNombre),          Mayus(despues.PrimerNombre));
            Revisar("Segundo nombre",       Mayus(antes.SegundoNombre),         Mayus(despues.SegundoNombre));
            Revisar("Apellido paterno",     Mayus(antes.ApellidoPaterno),       Mayus(despues.ApellidoPaterno));
            Revisar("Apellido materno",     Mayus(antes.ApellidoMaterno),       Mayus(despues.ApellidoMaterno));
            Revisar("Sexo",                 antes.Sexo,                         despues.Sexo);
            Revisar("Fecha de nacimiento",  antes.FechaNacimiento?.Date,        despues.FechaNacimiento?.Date);
            Revisar("CURP",                 Mayus(antes.Curp),                  Mayus(despues.Curp));
            Revisar("Correo electrónico",   Limpio(antes.Email),                Limpio(despues.Email));
            Revisar("Teléfono",             SoloDigitos(antes.Telefono),        SoloDigitos(despues.Telefono));
            Revisar("Celular",              SoloDigitos(antes.Celular),         SoloDigitos(despues.Celular));
            Revisar("Calle",                Mayus(antes.Calle),                 Mayus(despues.Calle));
            Revisar("No. exterior",         Mayus(antes.NoExterior),            Mayus(despues.NoExterior));
            Revisar("No. interior",         Mayus(antes.NoInterior),            Mayus(despues.NoInterior));
            Revisar("Código postal",        Limpio(antes.CodigoPostal),         Limpio(despues.CodigoPostal));
            Revisar("Colonia",              Mayus(antes.Colonia),               Mayus(despues.Colonia));
            Revisar("Ciudad",               Mayus(antes.Ciudad),                Mayus(despues.Ciudad));
            Revisar("Alergia",              antes.AllergiesId,                  despues.AllergiesId);
            Revisar("Condición médica",     Limpio(antes.Condicion),            Limpio(despues.Condicion));
            Revisar("Estado",               antes.Activo,                       despues.Activo);

            return campos;
        }

        /// <summary>"A", "A y B", "A, B y C".</summary>
        public static string UnirConY(IReadOnlyList<string> partes) =>
            partes.Count <= 1
                ? string.Join("", partes)
                : string.Join(", ", partes.Take(partes.Count - 1)) + " y " + partes[^1];

        // ================= Cliente STG (sistema viejo) =================

        private const string SP_CLIENTE_STG = "dbo.NewCisoft_STGClient";

        /// <summary>
        /// Trae del sistema viejo (STG) el nombre, CURP, contacto y domicilio del cliente y los pone
        /// en el alumno. Lo que traiga STG reemplaza lo capturado; si en STG un dato viene vacío,
        /// el recuadro se deja como estaba. Ojo: el No. cliente STG no es la matrícula del alumno.
        /// </summary>
        /// <returns>Error: no se pudo llenar (null si sí). Aviso: se llenó pero hay algo que revisar.</returns>
        public (string? Error, string? Aviso) LlenarDesdeStg(Alumno a, string? noCliente)
        {
            if (!int.TryParse((noCliente ?? "").Trim(), out int clientId) || clientId <= 0)
                return ("Escribe un número de cliente STG válido (solo números).", null);

            DataSet ds;
            try
            {
                ds = CISOFTDataOperations.Database.DataOperations.ExecuteProcedure(
                    CISOFTDataOperations.Database.Connection.NewCiSoft(),
                    SP_CLIENTE_STG,
                    P("@Option",    "SELECT"),
                    P("@ClientId",  clientId),
                    // Al editar se manda la matrícula para no avisar que el cliente "ya está" en este mismo alumno
                    P("@StudentId", int.TryParse(a.Matricula, out int studentId) ? (object)studentId : null));
            }
            catch (SqlException ex)
            {
                // Los RAISERROR del SP llegan aquí, por ejemplo "No existe ningún cliente con el número..."
                return (ex.Message, null);
            }

            if (ds == null || ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0)
                return ($"No se encontró el cliente {clientId} en STG.", null);

            DataRow r = ds.Tables[0].Rows[0];

            a.NoClienteStg = clientId.ToString();

            // Nombres "JUAN CARLOS" -> primer nombre "JUAN", segundo nombre "CARLOS"
            var (primero, segundo) = SepararNombres(Texto(r, "FirstNames"));
            Poner(primero,                            v => a.PrimerNombre    = v);
            Poner(segundo,                            v => a.SegundoNombre   = v);
            Poner(Texto(r, "PaternalSurname"),        v => a.ApellidoPaterno = v);
            Poner(Texto(r, "MaternalSurname"),        v => a.ApellidoMaterno = v);

            // Muchos clientes de STG solo tienen el nombre completo (columna Name) y vienen vacíos
            // Nombres / Apellido_Paterno / Apellido_Materno: en ese caso se separa el nombre completo
            bool soloNombreCompleto = Texto(r, "FirstNames") is null
                                   && Texto(r, "PaternalSurname") is null
                                   && Texto(r, "MaternalSurname") is null
                                   && Texto(r, "FullName") is not null;
            if (soloNombreCompleto)
            {
                var (n1, n2, ap, am) = SepararNombreCompleto(Texto(r, "FullName"));
                Poner(n1, v => a.PrimerNombre    = v);
                Poner(n2, v => a.SegundoNombre   = v);
                Poner(ap, v => a.ApellidoPaterno = v);
                Poner(am, v => a.ApellidoMaterno = v);
            }

            Poner(Texto(r, "CURP"),                  v => a.Curp            = v.ToUpperInvariant());
            Poner(PrimerCorreo(Texto(r, "Email")),    v => a.Email           = v);
            Poner(Telefono10(Texto(r, "Phone")),      v => a.Celular         = v);

            Poner(Texto(r, "Street"),                 v => a.Calle           = v);
            Poner(Texto(r, "ExtNumber"),              v => a.NoExterior      = v);
            Poner(Texto(r, "IntNumber"),              v => a.NoInterior      = v);
            Poner(Texto(r, "Neighborhood"),           v => a.Colonia         = v);
            Poner(Texto(r, "City"),                   v => a.Ciudad          = v);
            Poner(CodigoPostal5(Texto(r, "ZipCode")), v => a.CodigoPostal    = v);

            // Avisos: se llenó, pero conviene que el usuario lo revise
            var avisos = new List<string>();

            // if (r["ExistingStudentId"] != DBNull.Value)
            //     avisos.Add($"Este cliente STG ya está ligado al alumno con matrícula {r["ExistingStudentId"]}. Revisa que no sea un duplicado.");

            if (r["HasAddress"] != DBNull.Value && !Convert.ToBoolean(r["HasAddress"]))
                avisos.Add("El cliente no tiene domicilio registrado en STG.");

            if (r["IsActive"] != DBNull.Value && !Convert.ToBoolean(r["IsActive"]))
                avisos.Add("El cliente está inactivo en STG.");

            return (null, avisos.Count == 0 ? null : string.Join(" ", avisos));
        }

        /// <summary>Asigna solo si STG trae un valor; un dato vacío no borra lo capturado.</summary>
        private static void Poner(string? valor, Action<string> asignar)
        {
            if (!string.IsNullOrWhiteSpace(valor))
                asignar(valor.Trim());
        }

        private static (string? Primero, string? Resto) SepararNombres(string? nombres)
        {
            if (string.IsNullOrWhiteSpace(nombres))
                return (null, null);

            var partes = nombres.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            return (partes[0], partes.Length > 1 ? partes[1] : null);
        }

        // Partículas que van pegadas a la palabra siguiente: "DE LA CRUZ", "DEL RIO", "SAN JUAN"
        private static readonly HashSet<string> Particulas = new(StringComparer.OrdinalIgnoreCase)
        {
            "DE", "DEL", "LA", "LAS", "LOS", "Y", "SAN", "SANTA", "MC", "MAC", "VAN", "VON", "DA", "DI"
        };

        /// <summary>
        /// "PEREZ DE LA CRUZ JUAN CARLOS" -> ("JUAN", "CARLOS", "PEREZ", "DE LA CRUZ").
        /// En STG el nombre completo siempre viene como apellido paterno + apellido materno + nombre(s).
        /// </summary>
        private static (string? Primero, string? Segundo, string? Paterno, string? Materno) SepararNombreCompleto(string? completo)
        {
            if (string.IsNullOrWhiteSpace(completo))
                return (null, null, null, null);

            var palabras = completo.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            // Se juntan las partículas con la palabra que les sigue
            var partes = new List<string>();
            var pendiente = new List<string>();
            foreach (var p in palabras)
            {
                pendiente.Add(p);
                if (!Particulas.Contains(p))
                {
                    partes.Add(string.Join(" ", pendiente));
                    pendiente.Clear();
                }
            }
            if (pendiente.Count > 0)
                partes.Add(string.Join(" ", pendiente));

            switch (partes.Count)
            {
                case 1:  return (null, null, partes[0], null);              // solo apellido paterno
                case 2:  return (partes[1], null, partes[0], null);         // paterno + nombre
                default:
                    // Las dos primeras partes son los apellidos; todo lo que sigue son nombres
                    var nombres = partes.Skip(2).ToList();
                    return (nombres[0],
                            nombres.Count > 1 ? string.Join(" ", nombres.Skip(1)) : null,
                            partes[0],
                            partes[1]);
            }
        }

        // En STG a veces hay varios correos juntos ("a@x.com; b@x.com"): se toma el primero
        private static string? PrimerCorreo(string? correos) =>
            correos?.Split(new[] { ';', ',', ' ' }, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();

        // "+52 (637) 123-4567" -> "6371234567" (los últimos 10 dígitos)
        private static string? Telefono10(string? s)
        {
            var digitos = new string((s ?? "").Where(char.IsDigit).ToArray());
            return digitos.Length == 0 ? null : digitos.Length > 10 ? digitos[^10..] : digitos;
        }

        // "3700" -> "03700" (por si el código postal se guardó como número)
        private static string? CodigoPostal5(string? s)
        {
            var digitos = new string((s ?? "").Where(char.IsDigit).ToArray());
            return digitos.Length == 0 ? null : digitos.PadLeft(5, '0');
        }

        /// <summary>Lee una columna como texto; NULL de SQL se vuelve null de C#.</summary>
        private static string? Texto(DataRow r, string columna) =>
            r[columna] == DBNull.Value ? null : Convert.ToString(r[columna])?.Trim();

                // Convierte null de C# en NULL de SQL
        private static SqlParameter P(string nombre, object? valor) =>
            new SqlParameter(nombre, valor ?? DBNull.Value);

        // Texto vacío o con solo espacios se guarda como NULL
        private static string? Limpio(string? s) =>
            string.IsNullOrWhiteSpace(s) ? null : s.Trim();

        // Igual que Limpio, pero en MAYÚSCULAS
        private static string? Mayus(string? s) =>
            Limpio(s)?.ToUpperInvariant();

        // "662 123 4567" → 6621234567 (la columna es NUMERIC)
        private static decimal? SoloDigitos(string? s)
        {
            var digitos = new string((s ?? "").Where(char.IsDigit).ToArray());
            return digitos.Length == 0 ? null : decimal.Parse(digitos);
        }

        private static int? Entero(DataRow r, string columna) =>
            r[columna] == DBNull.Value ? null : Convert.ToInt32(r[columna]);

        private static string Normalizar(string? s)
        {
            var sb = new StringBuilder();
            foreach (var c in (s ?? "").Normalize(NormalizationForm.FormD))
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                    sb.Append(c);
            return sb.ToString().ToLowerInvariant();
        }
  
  
        private static Alumno Nuevo(string mat, string nom1, string nom2, string pat, string mat2, string tipo, string grupo, string email, string cel) => new()
        {
            Matricula = mat, PrimerNombre = nom1, SegundoNombre = nom2, ApellidoPaterno = pat, ApellidoMaterno = mat2,
            Tipo = tipo, Grupo = grupo, Email = email, Celular = cel, Ciudad = "Caborca"
        };
    }
}