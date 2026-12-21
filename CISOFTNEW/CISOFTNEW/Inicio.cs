using System;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Windows.Forms;
using CISOFTNEW.Controles;
using CISOFTNEW.Servicios;

namespace CISOFTNEW
{
    /// <summary>Pantalla de inicio (dashboard) que se muestra dentro de FrmMain.
    /// Diseño: inspo/bocetos de pantallas/rediseño1.png.
    /// Los indicadores se leen de la base al mostrarse. "Pendientes de pago" es un botón: abre
    /// FrmAdeudosPendientes y se pinta en amarillo cuando hay alumnos que deben.
    /// Los accesos (botones, tarjetas y filas) avisan con eventos y FrmMain abre la pantalla
    /// que corresponde.</summary>
    public partial class Inicio : UserControl
    {
        // ---------- Colores del diseño (rediseño1.png) ----------
        private static readonly Color Fondo = Color.FromArgb(242, 244, 245);            // fondo gris claro de la pantalla
        private static readonly Color TextoOscuro = Color.FromArgb(15, 30, 51);         // títulos y números
        private static readonly Color TextoSecundario = Color.FromArgb(91, 102, 117);   // fecha, descripciones
        private static readonly Color Marino = Color.FromArgb(22, 50, 92);              // botón "Nuevo alumno", íconos
        private static readonly Color MarinoOscuro = Color.FromArgb(12, 33, 66);        // hover del botón
        private static readonly Color Borde = Color.FromArgb(220, 226, 232);            // borde de las tarjetas
        private static readonly Color BordeHover = Color.FromArgb(150, 172, 199);       // borde al pasar el mouse
        private static readonly Color FondoHover = Color.FromArgb(247, 250, 253);       // tarjeta al pasar el mouse
        private static readonly Color FondoFilaHover = Color.FromArgb(241, 245, 250);   // fila de Administración al pasar el mouse
        private static readonly Color CuadroIcono = Color.FromArgb(230, 237, 245);      // cuadro azul claro de los íconos
        private static readonly Color Flecha = Color.FromArgb(107, 119, 133);           // flecha ›

        // "Pendientes de pago" cuando hay alumnos que deben
        private static readonly Color AmbarFondo = Color.FromArgb(255, 248, 235);
        private static readonly Color AmbarBorde = Color.FromArgb(240, 217, 168);
        private static readonly Color AmbarFondoHover = Color.FromArgb(255, 241, 214);
        private static readonly Color AmbarBordeHover = Color.FromArgb(226, 182, 92);
        private static readonly Color AmbarCuadro = Color.FromArgb(252, 233, 198);
        private static readonly Color AmbarIcono = Color.FromArgb(138, 83, 0);
        private static readonly Color AmbarInsignia = Color.FromArgb(252, 228, 174);
        private static readonly Color AmbarInsigniaTexto = Color.FromArgb(122, 74, 0);

        // Valores de los indicadores (se llenan desde la base al cargar)
        private Label lblActiveStudents = null!;
        private Label lblGroupsInProgress = null!;
        private Label lblPendingPayments = null!;

        // Piezas de "Pendientes de pago" que cambian de color según haya adeudos
        private PanelRedondeado _tarjetaPendientes = null!;
        private PanelRedondeado _cuadroPendientes = null!;
        private Label _iconoPendientes = null!;
        private PanelRedondeado _insigniaPendientes = null!;
        private Action<bool> _pintarPendientes = null!;
        private bool _hayPendientes;

        // Fila de los indicadores en tlpInicio (su alto se calcula con las fuentes, ver AltoIndicadores)
        private const int FilaIndicadores = 2;

        // Fuentes
        private static readonly Font FuenteTituloIndicador = new Font("Segoe UI", 10F);
        private static readonly Font FuenteValorIndicador = new Font("Segoe UI", 24F, FontStyle.Bold);
        private static readonly Font FuenteTituloTarjeta = new Font("Segoe UI Semibold", 11.5F);
        private static readonly Font FuenteDescripcion = new Font("Segoe UI", 9.5F);
        private static readonly Font FuenteSeccion = new Font("Segoe UI", 13F, FontStyle.Bold);

        // Tamaño de los cuadros de ícono de las tarjetas grandes
        private const int LadoIcono = 48;

        // Plegar / mostrar los indicadores
        private Control _indicadores = null!;
        private Label lblResumenFlecha = null!;
        private BotonRedondeado btnResumenAccion = null!;
        private bool _indicadoresVisibles = true;

        // Se recuerda entre sesiones, por usuario de Windows
        private static readonly string ArchivoPreferencias = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "CISOFTNEW",
            "inicio.config");

        public event EventHandler? NuevoAlumnoClick;
        public event EventHandler? RegistrarPagoClick;

        /// <summary>Clic en una tarjeta de módulo, catálogo o fila de administración.
        /// Manda el destino ("alumnos", "maestros", "pagos"...); FrmMain decide qué abrir.</summary>
        public event Action<string>? AccesoClick;

        public Inicio(string nombreUsuario)
        {
            InitializeComponent();

            BackColor = Fondo;

            tlpInicio.Controls.Add(
                CrearEncabezado(nombreUsuario),
                0,
                0);

            tlpInicio.Controls.Add(
                CrearTituloResumen(),
                0,
                1);

            _indicadores = CrearIndicadores();

            tlpInicio.Controls.Add(
                _indicadores,
                0,
                FilaIndicadores);

            tlpInicio.Controls.Add(
                CrearTituloSeccion("Académico"),
                0,
                3);

            tlpInicio.Controls.Add(
                CrearAcademico(),
                0,
                4);

            tlpInicio.Controls.Add(
                CrearAdministracionYCatalogos(),
                0,
                5);

            _indicadoresVisibles =
                LeerIndicadoresVisibles();

            AplicarIndicadores();

            // Los números se leen al mostrarse; FrmMain crea un Inicio nuevo
            // cada vez que se vuelve al dashboard, así que siempre están al día.
            Load += async (sender, e) =>
            {
                // Se vuelve a aplicar ya con la escala de Windows (125 %, 150 %...) aplicada
                AplicarIndicadores();

                await CargarIndicadoresAsync();
            };
        }

        /// <summary>
        /// Alto de la fila de indicadores: título + número + relleno de la tarjeta + separación.
        /// Se calcula con el alto real de las fuentes para que el número no se corte
        /// cuando Windows usa una escala mayor a 100 %.
        /// </summary>
        private float AltoIndicadores()
        {
            int relleno = LogicalToDeviceUnits(16) * 2;      // Padding de arriba y abajo de la tarjeta
            int separacion = LogicalToDeviceUnits(14);       // Margin inferior de la tabla
            int holgura = LogicalToDeviceUnits(10);

            int contenido = Math.Max(
                LogicalToDeviceUnits(LadoIcono),
                FuenteTituloIndicador.Height + FuenteValorIndicador.Height);

            return relleno
                + contenido
                + holgura
                + separacion;
        }

        // ---------- Datos de los indicadores ----------

        /// <summary>Lee los alumnos y grupos activos con los mismos servicios
        /// que usan las pantallas de Alumnos y Grupos, y los alumnos con adeudo.</summary>
        private async Task CargarIndicadoresAsync()
        {
            // En segundo plano para no congelar la pantalla mientras responde la base
            Task<int?> alumnos = Task.Run(
                ContarAlumnosActivos);

            Task<int?> grupos = Task.Run(
                ContarGruposActivos);

            Task<int?> deudores = Task.Run(
                ContarAlumnosConAdeudo);

            MostrarValor(
                lblActiveStudents,
                await alumnos);

            MostrarValor(
                lblGroupsInProgress,
                await grupos);

            int? pendientes = await deudores;

            MostrarValor(
                lblPendingPayments,
                pendientes);

            ActualizarPendientes(pendientes);
        }

        private static int? ContarAlumnosConAdeudo()
        {
            try
            {
                var servicio = new ServicioAdeudosPendientes();
                return servicio.ContarAlumnosConAdeudo();
            }
            catch
            {
                // Si falla la conexión, la tarjeta conserva "—".
                return null;
            }
        }

        /// <summary>Alumnos que no están dados de baja (filtro "Activo" de la pantalla Alumnos).</summary>
        private static int? ContarAlumnosActivos()
        {
            try
            {
                ServicioAlumnos servicio = new ServicioAlumnos();

                servicio.CargarAlumnos();

                return servicio.Buscar(
                    "",
                    "",
                    "",
                    "Activo").Count;
            }
            catch
            {
                // Sin conexión: la tarjeta se queda en "—"
                return null;
            }
        }

        /// <summary>Grupos activos del periodo escolar activo (filtro "Activos" de la pantalla Grupos).</summary>
        private static int? ContarGruposActivos()
        {
            try
            {
                ServicioGrupos servicio = new ServicioGrupos(
                    new ServicioPeriodosEscolares());

                // Sin periodo activo, la pantalla de Grupos mostraría otro periodo; aquí no cuenta
                if (servicio.PeriodoActivo is null)
                {
                    return 0;
                }

                return servicio.Buscar(
                    "",
                    true,
                    null,
                    null,
                    null).Count;
            }
            catch
            {
                return null;
            }
        }

        private void MostrarValor(
            Label etiqueta,
            int? valor)
        {
            // Pudo cerrarse el Inicio mientras se consultaba la base
            if (IsDisposed || etiqueta.IsDisposed)
            {
                return;
            }

            etiqueta.Text = valor is int numero
                ? numero.ToString("N0", new CultureInfo("es-MX"))
                : "—";
        }

        /// <summary>Con al menos un alumno que debe, la tarjeta se pinta en amarillo
        /// con "Requiere atención"; con 0 (o sin conexión) se ve blanca como las demás.</summary>
        private void ActualizarPendientes(int? valor)
        {
            if (IsDisposed)
            {
                return;
            }

            _hayPendientes = valor > 0;

            _insigniaPendientes.Visible = _hayPendientes;
            _cuadroPendientes.BackColor = _hayPendientes ? AmbarCuadro : CuadroIcono;
            _iconoPendientes.ForeColor = _hayPendientes ? AmbarIcono : Marino;

            bool encima = _tarjetaPendientes.ClientRectangle.Contains(
                _tarjetaPendientes.PointToClient(Cursor.Position));

            _pintarPendientes(encima);
        }

        // ---------- Resumen: título que pliega o muestra los indicadores ----------

        private Control CrearTituloResumen()
        {
            TableLayoutPanel fila = CrearTabla(2);
            fila.Margin = new Padding(0);
            fila.ColumnStyles.Clear();
            fila.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            fila.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            FlowLayoutPanel titulo = new FlowLayoutPanel();
            titulo.AutoSize = true;
            titulo.Anchor = AnchorStyles.Left;
            titulo.Margin = new Padding(0);
            titulo.WrapContents = false;
            titulo.BackColor = Color.Transparent;

            lblResumenFlecha = CrearIcono(
                "E70E",
                10F,
                TextoOscuro);
            lblResumenFlecha.AutoSize = false;
            lblResumenFlecha.Size = new Size(26, 36);
            lblResumenFlecha.Margin = new Padding(0);
            lblResumenFlecha.TextAlign = ContentAlignment.MiddleLeft;

            Label lblTitulo = new Label();
            lblTitulo.AutoSize = false;
            lblTitulo.Size = new Size(110, 36);
            lblTitulo.Margin = new Padding(0);
            lblTitulo.Text = "Resumen";
            lblTitulo.Font = FuenteSeccion;
            lblTitulo.ForeColor = TextoOscuro;
            lblTitulo.BackColor = Color.Transparent;
            lblTitulo.TextAlign = ContentAlignment.MiddleLeft;

            titulo.Controls.Add(lblResumenFlecha);
            titulo.Controls.Add(lblTitulo);

            // Clic en la flecha o en "Resumen"
            foreach (Control control in new Control[] { titulo, lblResumenFlecha, lblTitulo })
            {
                control.Cursor = Cursors.Hand;
                control.Click += (sender, e) =>
                    AlternarIndicadores();
            }

            // Botón "Ocultar datos" / "Mostrar datos"
            btnResumenAccion = new BotonRedondeado();
            btnResumenAccion.Icono = "E890";
            btnResumenAccion.Size = new Size(168, 44);
            btnResumenAccion.Anchor = AnchorStyles.Right;
            btnResumenAccion.Margin = new Padding(0);
            btnResumenAccion.Radio = 10;
            btnResumenAccion.BackColor = Color.White;
            btnResumenAccion.ColorHover = FondoFilaHover;
            btnResumenAccion.ForeColor = TextoOscuro;
            btnResumenAccion.ColorBorde = Borde;
            btnResumenAccion.GrosorBorde = 1F;
            btnResumenAccion.Font = new Font("Segoe UI Semibold", 10F);
            btnResumenAccion.Click += (sender, e) =>
                AlternarIndicadores();

            fila.Controls.Add(titulo, 0, 0);
            fila.Controls.Add(btnResumenAccion, 1, 0);

            return fila;
        }

        private void AlternarIndicadores()
        {
            _indicadoresVisibles = !_indicadoresVisibles;

            AplicarIndicadores();

            GuardarIndicadoresVisibles(
                _indicadoresVisibles);
        }

        private void AplicarIndicadores()
        {
            _indicadores.Visible = _indicadoresVisibles;

            tlpInicio.RowStyles[FilaIndicadores].Height = _indicadoresVisibles
                ? AltoIndicadores()
                : 0F;

            // E70E = flecha arriba (se puede plegar), E70D = flecha abajo (se puede mostrar)
            lblResumenFlecha.Text = char.ConvertFromUtf32(
                _indicadoresVisibles ? 0xE70E : 0xE70D);

            btnResumenAccion.Text = _indicadoresVisibles
                ? "Ocultar datos"
                : "Mostrar datos";
        }

        private static bool LeerIndicadoresVisibles()
        {
            try
            {
                return !File.Exists(ArchivoPreferencias)
                    || File.ReadAllText(ArchivoPreferencias).Trim() != "indicadores=0";
            }
            catch
            {
                // Si no se puede leer, se muestran
                return true;
            }
        }

        private static void GuardarIndicadoresVisibles(bool visibles)
        {
            try
            {
                Directory.CreateDirectory(
                    Path.GetDirectoryName(ArchivoPreferencias)!);

                File.WriteAllText(
                    ArchivoPreferencias,
                    visibles ? "indicadores=1" : "indicadores=0");
            }
            catch
            {
                // No es grave: la próxima vez se muestran
            }
        }

        // ---------- Encabezado: fecha, saludo y accesos rápidos ----------

        private Control CrearEncabezado(string nombreUsuario)
        {
            TableLayoutPanel encabezado = CrearTabla(2);

            encabezado.ColumnStyles.Clear();
            encabezado.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            encabezado.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            // Fecha + saludo
            Panel textos = new Panel();
            textos.Dock = DockStyle.Fill;
            textos.Margin = new Padding(0);
            textos.BackColor = Color.Transparent;

            Label lblSaludo = new Label();
            lblSaludo.Dock = DockStyle.Fill;
            lblSaludo.Text = ObtenerSaludo() + ", " + nombreUsuario;
            lblSaludo.Font = new Font("Segoe UI", 22F, FontStyle.Bold);
            lblSaludo.ForeColor = TextoOscuro;
            lblSaludo.BackColor = Color.Transparent;
            lblSaludo.TextAlign = ContentAlignment.TopLeft;

            Label lblFecha = new Label();
            lblFecha.Dock = DockStyle.Top;
            lblFecha.Height = 26;
            // Fecha en español, p. ej. "Jueves, 17 de diciembre"
            string fecha = DateTime.Now.ToString(
                "dddd, d 'de' MMMM",
                new CultureInfo("es-MX"));
            lblFecha.Text = char.ToUpper(fecha[0]) + fecha.Substring(1);
            lblFecha.Font = new Font("Segoe UI Semibold", 10F);
            lblFecha.ForeColor = TextoSecundario;
            lblFecha.BackColor = Color.Transparent;
            lblFecha.TextAlign = ContentAlignment.BottomLeft;

            // El de Dock Fill se agrega primero para que el de Dock Top quede arriba
            textos.Controls.Add(lblSaludo);
            textos.Controls.Add(lblFecha);

            // Botones de acceso rápido
            FlowLayoutPanel acciones = new FlowLayoutPanel();
            acciones.AutoSize = true;
            acciones.WrapContents = false;
            acciones.Anchor = AnchorStyles.Right;
            acciones.Margin = new Padding(0);
            acciones.BackColor = Color.Transparent;

            BotonRedondeado btnNewStudent = new BotonRedondeado();
            btnNewStudent.Text = "Nuevo alumno";
            btnNewStudent.Icono = "E8FA";
            btnNewStudent.Size = new Size(206, 58);
            btnNewStudent.Margin = new Padding(0, 0, 8, 0);
            btnNewStudent.Radio = 10;
            btnNewStudent.BackColor = Marino;
            btnNewStudent.ColorHover = MarinoOscuro;
            btnNewStudent.ForeColor = Color.White;
            btnNewStudent.Font = new Font("Segoe UI Semibold", 11F);
            btnNewStudent.Click += (s, e) => NuevoAlumnoClick?.Invoke(this, EventArgs.Empty);

            BotonRedondeado btnRegisterPayment = new BotonRedondeado();
            btnRegisterPayment.Text = "Registrar pago";
            btnRegisterPayment.Icono = "E8C7";
            btnRegisterPayment.Size = new Size(206, 58);
            btnRegisterPayment.Margin = new Padding(0);
            btnRegisterPayment.Radio = 10;
            btnRegisterPayment.BackColor = Color.White;
            btnRegisterPayment.ColorHover = FondoFilaHover;
            btnRegisterPayment.ForeColor = Marino;
            btnRegisterPayment.ColorBorde = Marino;
            btnRegisterPayment.GrosorBorde = 1F;
            btnRegisterPayment.Font = new Font("Segoe UI Semibold", 11F);
            btnRegisterPayment.Click += (s, e) => RegistrarPagoClick?.Invoke(this, EventArgs.Empty);

            acciones.Controls.Add(btnNewStudent);
            acciones.Controls.Add(btnRegisterPayment);

            encabezado.Controls.Add(textos, 0, 0);
            encabezado.Controls.Add(acciones, 1, 0);

            return encabezado;
        }

        private static string ObtenerSaludo()
        {
            int hora = DateTime.Now.Hour;

            if (hora < 12)
            {
                return "Buenos días";
            }

            if (hora < 19)
            {
                return "Buenas tardes";
            }

            return "Buenas noches";
        }

        // ---------- Indicadores ----------

        private Control CrearIndicadores()
        {
            TableLayoutPanel indicadores = CrearTabla(3);

            lblActiveStudents = CrearValorIndicador();
            lblGroupsInProgress = CrearValorIndicador();
            lblPendingPayments = CrearValorIndicador();

            // Alumnos y grupos activos: solo informativos (sin clic ni hover)
            indicadores.Controls.Add(
                CrearTarjetaIndicador("Alumnos activos", "E716", lblActiveStudents, out _, out _),
                0,
                0);

            indicadores.Controls.Add(
                CrearTarjetaIndicador("Grupos activos", "E7BE", lblGroupsInProgress, out _, out _),
                1,
                0);

            // Pendientes de pago: es un botón; abre la ventana de adeudos
            _tarjetaPendientes = CrearTarjetaIndicador(
                "Pendientes de pago",
                "E7BA",
                lblPendingPayments,
                out _cuadroPendientes,
                out _iconoPendientes);

            _insigniaPendientes = CrearInsignia("Requiere atención");
            _insigniaPendientes.Visible = false;
            lblPendingPayments.Parent!.Controls.Add(_insigniaPendientes);

            ConectarClick(_tarjetaPendientes, AbrirAdeudosPendientes);

            _pintarPendientes = ConectarHover(
                _tarjetaPendientes,
                () => _hayPendientes
                    ? (AmbarFondo, AmbarBorde, AmbarFondoHover, AmbarBordeHover)
                    : (Color.White, Borde, FondoHover, BordeHover));

            indicadores.Controls.Add(
                _tarjetaPendientes,
                2,
                0);

            AjustarSeparacion(indicadores);

            return indicadores;
        }

        /// <summary>Pone la manita y el clic en el control y en todo lo que tiene adentro.</summary>
        private void ConectarClick(Control control, EventHandler evento)
        {
            control.Cursor = Cursors.Hand;
            control.Click += evento;

            foreach (Control hijo in control.Controls)
                ConectarClick(hijo, evento);
        }

        private void AbrirAdeudosPendientes(object? sender, EventArgs e)
        {
            using (var ventana = new FrmAdeudosPendientes())
            {
                ventana.ShowDialog(FindForm());
            }
        }

        private Label CrearValorIndicador()
        {
            Label valor = new Label();

            valor.AutoSize = true;
            valor.Margin = new Padding(0);
            valor.Text = "—";
            valor.Font = FuenteValorIndicador;
            valor.ForeColor = TextoOscuro;
            valor.BackColor = Color.Transparent;

            return valor;
        }

        /// <summary>Tarjeta de indicador: cuadro con ícono, título y número.</summary>
        private PanelRedondeado CrearTarjetaIndicador(
            string titulo,
            string icono,
            Label valor,
            out PanelRedondeado cuadro,
            out Label lblIcono)
        {
            PanelRedondeado tarjeta = CrearTarjeta();
            tarjeta.Padding = new Padding(22, 16, 18, 16);

            cuadro = CrearCuadroIcono(icono, LadoIcono, 15F, out lblIcono);

            Label lblTitulo = new Label();
            lblTitulo.AutoSize = true;
            lblTitulo.Anchor = AnchorStyles.Left | AnchorStyles.Bottom;
            lblTitulo.Margin = new Padding(0);
            lblTitulo.Text = titulo;
            lblTitulo.Font = FuenteTituloIndicador;
            lblTitulo.ForeColor = TextoSecundario;
            lblTitulo.BackColor = Color.Transparent;

            // Número + insignia ("Requiere atención") en la misma línea
            FlowLayoutPanel linea = new FlowLayoutPanel();
            linea.AutoSize = true;
            linea.Anchor = AnchorStyles.Left | AnchorStyles.Top;
            linea.Margin = new Padding(0);
            linea.WrapContents = false;
            linea.BackColor = Color.Transparent;
            linea.Controls.Add(valor);

            tarjeta.Controls.Add(
                CrearFilaConIcono(
                    cuadro,
                    CrearTextos(lblTitulo, linea),
                    conFlecha: false));

            return tarjeta;
        }

        /// <summary>Etiqueta redondeada amarilla junto al número de "Pendientes de pago".</summary>
        private static PanelRedondeado CrearInsignia(string texto)
        {
            Font fuente = new Font("Segoe UI Semibold", 9F);
            Size medida = TextRenderer.MeasureText(texto, fuente);

            PanelRedondeado insignia = new PanelRedondeado();
            insignia.Radio = 11;
            insignia.Padding = new Padding(0);
            insignia.BackColor = AmbarInsignia;
            insignia.Size = new Size(medida.Width + 18, medida.Height + 8);
            // Centrada a la altura del número
            insignia.Margin = new Padding(12, 13, 0, 0);

            Label lbl = new Label();
            lbl.Dock = DockStyle.Fill;
            lbl.Text = texto;
            lbl.Font = fuente;
            lbl.ForeColor = AmbarInsigniaTexto;
            lbl.BackColor = Color.Transparent;
            lbl.TextAlign = ContentAlignment.MiddleCenter;

            insignia.Controls.Add(lbl);

            return insignia;
        }

        // ---------- Académico ----------

        private Control CrearAcademico()
        {
            TableLayoutPanel academico = CrearTabla(3);

            academico.Controls.Add(
                CrearTarjetaModulo("Alumnos", "Registro y seguimiento", "E716", "alumnos"),
                0,
                0);

            academico.Controls.Add(
                CrearTarjetaModulo("Maestros", "Personal y horarios", "E77B", "maestros"),
                1,
                0);

            academico.Controls.Add(
                CrearTarjetaModulo("Grupos", "Grupos y clases", "E7BE", "grupos"),
                2,
                0);

            AjustarSeparacion(academico);

            return academico;
        }

        private PanelRedondeado CrearTarjetaModulo(
            string titulo,
            string descripcion,
            string icono,
            string destino)
        {
            PanelRedondeado tarjeta = CrearTarjeta();
            tarjeta.Padding = new Padding(20, 12, 20, 12);

            tarjeta.Controls.Add(
                CrearFilaConIcono(
                    CrearCuadroIcono(icono, LadoIcono, 15F, out _),
                    CrearTextos(titulo, descripcion),
                    conFlecha: true));

            ConectarAcceso(tarjeta, destino);
            ConectarHover(tarjeta, () => (Color.White, Borde, FondoHover, BordeHover));

            return tarjeta;
        }

        // ---------- Administración + Catálogos ----------

        private Control CrearAdministracionYCatalogos()
        {
            TableLayoutPanel inferior = CrearTabla(2);

            inferior.ColumnStyles.Clear();
            inferior.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40F));
            inferior.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60F));

            inferior.RowCount = 2;
            inferior.RowStyles.Clear();
            inferior.RowStyles.Add(new RowStyle(SizeType.Absolute, 44F));
            inferior.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            Control administracion = CrearAdministracion();
            administracion.Margin = new Padding(0, 0, 24, 0);

            Control tituloAdministracion = CrearTituloSeccion("Administración");
            tituloAdministracion.Margin = new Padding(0, 0, 24, 0);

            inferior.Controls.Add(tituloAdministracion, 0, 0);
            inferior.Controls.Add(CrearTituloCatalogos(), 1, 0);
            inferior.Controls.Add(administracion, 0, 1);
            inferior.Controls.Add(CrearCatalogos(), 1, 1);

            return inferior;
        }

        /// <summary>Una tarjeta con dos filas (Pagos y Reportes) separadas por una línea.</summary>
        private Control CrearAdministracion()
        {
            PanelRedondeado tarjeta = CrearTarjeta();
            tarjeta.Dock = DockStyle.Top;
            tarjeta.Height = 156;
            tarjeta.Padding = new Padding(4);

            TableLayoutPanel filas = new TableLayoutPanel();
            filas.Dock = DockStyle.Fill;
            filas.Margin = new Padding(0);
            filas.BackColor = Color.Transparent;
            filas.ColumnCount = 1;
            filas.RowCount = 3;
            filas.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            filas.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            filas.RowStyles.Add(new RowStyle(SizeType.Absolute, 1F));
            filas.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));

            Panel separador = new Panel();
            separador.Dock = DockStyle.Fill;
            separador.Margin = new Padding(0);
            separador.BackColor = Borde;

            filas.Controls.Add(CrearFilaAdministracion("Pagos", "Consulta e historial de pagos", "E8C7", "pagos"), 0, 0);
            filas.Controls.Add(separador, 0, 1);
            filas.Controls.Add(CrearFilaAdministracion("Reportes", "Informes del sistema", "E9F9", "reportes"), 0, 2);

            tarjeta.Controls.Add(filas);

            // Se envuelve para que la tarjeta quede con su alto y no se estire a toda la celda
            Panel contenedor = new Panel();
            contenedor.Dock = DockStyle.Fill;
            contenedor.Margin = new Padding(0);
            contenedor.BackColor = Color.Transparent;
            contenedor.Controls.Add(tarjeta);

            return contenedor;
        }

        private PanelRedondeado CrearFilaAdministracion(
            string titulo,
            string descripcion,
            string icono,
            string destino)
        {
            PanelRedondeado fila = new PanelRedondeado();
            fila.Dock = DockStyle.Fill;
            fila.Margin = new Padding(0);
            fila.Radio = 10;
            fila.Padding = new Padding(16, 6, 16, 6);
            fila.BackColor = Color.White;

            fila.Controls.Add(
                CrearFilaConIcono(
                    CrearCuadroIcono(icono, 42, 13F, out _),
                    CrearTextos(titulo, descripcion),
                    conFlecha: true));

            ConectarAcceso(fila, destino);
            ConectarHover(fila, () => (Color.White, Color.Transparent, FondoFilaHover, Color.Transparent));

            return fila;
        }

        /// <summary>"Catálogos · configuración".</summary>
        private static Control CrearTituloCatalogos()
        {
            FlowLayoutPanel titulo = new FlowLayoutPanel();
            titulo.Dock = DockStyle.Fill;
            titulo.Margin = new Padding(0);
            titulo.WrapContents = false;
            titulo.BackColor = Color.Transparent;

            Label lblTitulo = CrearTituloSeccion("Catálogos");
            lblTitulo.Dock = DockStyle.None;
            lblTitulo.AutoSize = true;
            lblTitulo.Margin = new Padding(0, 10, 0, 0);

            Label lblNota = new Label();
            lblNota.AutoSize = true;
            lblNota.Margin = new Padding(0, 15, 0, 0);
            //lblNota.Text = "· configuración";
            lblNota.Font = new Font("Segoe UI Semibold", 9.5F);
            lblNota.ForeColor = TextoSecundario;
            lblNota.BackColor = Color.Transparent;

            titulo.Controls.Add(lblTitulo);
            titulo.Controls.Add(lblNota);

            return titulo;
        }

        /// <summary>Cuatro tarjetas chicas en dos filas.</summary>
        private Control CrearCatalogos()
        {
            TableLayoutPanel lista = new TableLayoutPanel();
            lista.Dock = DockStyle.Top;
            lista.Height = 140;
            lista.Margin = new Padding(0);
            lista.BackColor = Color.Transparent;
            lista.ColumnCount = 2;
            lista.RowCount = 2;
            lista.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            lista.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            lista.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            lista.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));

            lista.Controls.Add(CrearTarjetaCatalogo("Niveles", "E9D2", "niveles"), 0, 0);
            lista.Controls.Add(CrearTarjetaCatalogo("Libros", "E8F1", "libros"), 1, 0);
            lista.Controls.Add(CrearTarjetaCatalogo("Tipos de estudiante", "E8EC", "tiposEstudiante"), 0, 1);
            lista.Controls.Add(CrearTarjetaCatalogo("Tipos de sangre", "E95E", "tiposSangre"), 1, 1);

            // Separación entre tarjetas: a la derecha de la 1.ª columna y abajo de la 1.ª fila
            foreach (Control tarjeta in lista.Controls)
            {
                tarjeta.Margin = new Padding(
                    0,
                    0,
                    lista.GetColumn(tarjeta) == 0 ? 12 : 0,
                    lista.GetRow(tarjeta) == 0 ? 12 : 0);
            }

            Panel contenedor = new Panel();
            contenedor.Dock = DockStyle.Fill;
            contenedor.Margin = new Padding(0);
            contenedor.BackColor = Color.Transparent;
            contenedor.Controls.Add(lista);

            return contenedor;
        }

        private PanelRedondeado CrearTarjetaCatalogo(
            string texto,
            string icono,
            string destino)
        {
            PanelRedondeado tarjeta = CrearTarjeta();
            tarjeta.Radio = 12;
            tarjeta.Padding = new Padding(16, 8, 16, 8);

            Label lblTexto = new Label();
            lblTexto.AutoSize = true;
            lblTexto.Anchor = AnchorStyles.Left;
            lblTexto.Margin = new Padding(0);
            lblTexto.Text = texto;
            lblTexto.Font = new Font("Segoe UI Semibold", 11F);
            lblTexto.ForeColor = TextoOscuro;
            lblTexto.BackColor = Color.Transparent;

            tarjeta.Controls.Add(
                CrearFilaConIcono(
                    CrearCuadroIcono(icono, 36, 12F, out _),
                    lblTexto,
                    conFlecha: true));

            ConectarAcceso(tarjeta, destino);
            ConectarHover(tarjeta, () => (Color.White, Borde, FondoHover, BordeHover));

            return tarjeta;
        }

        // ---------- Clic y hover ----------

        /// <summary>Conecta el clic del control y de todo lo que tiene adentro
        /// (íconos y textos), para que responda donde sea que se haga clic.</summary>
        private void ConectarAcceso(
            Control control,
            string destino)
        {
            control.Cursor = Cursors.Hand;
            control.Click += (s, e) => AccesoClick?.Invoke(destino);

            foreach (Control hijo in control.Controls)
            {
                ConectarAcceso(hijo, destino);
            }
        }

        /// <summary>
        /// Cambia fondo y borde de la tarjeta mientras el mouse está encima, también sobre sus
        /// íconos y textos (cada uno avisa su propia entrada y salida). Los colores se piden cada vez,
        /// por eso "Pendientes de pago" puede cambiarlos al saber si hay adeudos.
        /// Regresa la función que pinta la tarjeta (true = mouse encima).
        /// </summary>
        private static Action<bool> ConectarHover(
            PanelRedondeado tarjeta,
            Func<(Color Fondo, Color Borde, Color FondoHover, Color BordeHover)> colores)
        {
            void Pintar(bool encima)
            {
                if (tarjeta.IsDisposed)
                {
                    return;
                }

                var c = colores();
                tarjeta.BackColor = encima ? c.FondoHover : c.Fondo;
                tarjeta.ColorBorde = encima ? c.BordeHover : c.Borde;

                // Los hijos (cuadro del ícono, textos) toman el fondo de la tarjeta al repintarse
                tarjeta.Invalidate(true);
            }

            void Enganchar(Control control)
            {
                control.MouseEnter += (s, e) => Pintar(true);

                control.MouseLeave += (s, e) =>
                {
                    // Al pasar de la tarjeta a un texto de adentro también hay MouseLeave: se ignora
                    if (tarjeta.IsDisposed
                        || tarjeta.ClientRectangle.Contains(tarjeta.PointToClient(Cursor.Position)))
                    {
                        return;
                    }

                    Pintar(false);
                };

                foreach (Control hijo in control.Controls)
                {
                    Enganchar(hijo);
                }
            }

            Enganchar(tarjeta);
            Pintar(false);

            return Pintar;
        }

        // ---------- Piezas reutilizables ----------

        /// <summary>Tabla de una fila con N columnas del mismo ancho.</summary>
        private static TableLayoutPanel CrearTabla(int columnas)
        {
            TableLayoutPanel tabla = new TableLayoutPanel();

            tabla.Dock = DockStyle.Fill;
            tabla.Margin = new Padding(0, 0, 0, 14);
            tabla.BackColor = Color.Transparent;
            tabla.ColumnCount = columnas;
            tabla.RowCount = 1;
            tabla.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            for (int i = 0; i < columnas; i++)
            {
                tabla.ColumnStyles.Add(
                    new ColumnStyle(SizeType.Percent, 100F / columnas));
            }

            return tabla;
        }

        /// <summary>Deja un espacio entre tarjetas de la misma fila (la última no lleva).</summary>
        private static void AjustarSeparacion(TableLayoutPanel tabla)
        {
            foreach (Control control in tabla.Controls)
            {
                bool esUltima =
                    tabla.GetColumn(control) == tabla.ColumnCount - 1;

                control.Margin = esUltima
                    ? new Padding(0)
                    : new Padding(0, 0, 16, 0);
            }
        }

        /// <summary>Tarjeta blanca con borde gris claro.</summary>
        private static PanelRedondeado CrearTarjeta()
        {
            PanelRedondeado tarjeta = new PanelRedondeado();

            tarjeta.Dock = DockStyle.Fill;
            tarjeta.Radio = 14;
            tarjeta.Padding = new Padding(18, 14, 18, 14);
            tarjeta.BackColor = Color.White;
            tarjeta.ColorBorde = Borde;
            tarjeta.GrosorBorde = 1F;

            return tarjeta;
        }

        /// <summary>Cuadro redondeado azul claro con un ícono al centro.</summary>
        private static PanelRedondeado CrearCuadroIcono(
            string icono,
            int lado,
            float tamanoIcono,
            out Label lblIcono)
        {
            PanelRedondeado cuadro = new PanelRedondeado();
            cuadro.Size = new Size(lado, lado);
            cuadro.Radio = 10;
            cuadro.Padding = new Padding(0);
            cuadro.Anchor = AnchorStyles.Left;
            cuadro.BackColor = CuadroIcono;

            lblIcono = CrearIcono(icono, tamanoIcono, Marino);
            lblIcono.Dock = DockStyle.Fill;
            lblIcono.TextAlign = ContentAlignment.MiddleCenter;
            cuadro.Controls.Add(lblIcono);

            return cuadro;
        }

        /// <summary>Ícono a la izquierda, textos al centro y, si se pide, la flecha › a la derecha.</summary>
        private static TableLayoutPanel CrearFilaConIcono(
            Control cuadro,
            Control textos,
            bool conFlecha)
        {
            TableLayoutPanel fila = new TableLayoutPanel();
            fila.Dock = DockStyle.Fill;
            fila.Margin = new Padding(0);
            fila.BackColor = Color.Transparent;
            fila.ColumnCount = 3;
            fila.RowCount = 1;
            fila.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            fila.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            fila.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            fila.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            cuadro.Margin = new Padding(0, 0, 16, 0);

            fila.Controls.Add(cuadro, 0, 0);
            fila.Controls.Add(textos, 1, 0);

            if (conFlecha)
            {
                Label lblFlecha = CrearIcono("E76C", 11F, Flecha);
                lblFlecha.AutoSize = true;
                lblFlecha.Anchor = AnchorStyles.Right;
                lblFlecha.Margin = new Padding(8, 0, 0, 0);

                fila.Controls.Add(lblFlecha, 2, 0);
            }

            return fila;
        }

        /// <summary>Título arriba y descripción abajo, centrados a la altura del ícono.</summary>
        private static Control CrearTextos(
            string titulo,
            string descripcion)
        {
            Label lblTitulo = new Label();
            lblTitulo.AutoSize = true;
            lblTitulo.Anchor = AnchorStyles.Left | AnchorStyles.Bottom;
            lblTitulo.Margin = new Padding(0);
            lblTitulo.Text = titulo;
            lblTitulo.Font = FuenteTituloTarjeta;
            lblTitulo.ForeColor = TextoOscuro;
            lblTitulo.BackColor = Color.Transparent;

            Label lblDescripcion = new Label();
            lblDescripcion.AutoSize = true;
            lblDescripcion.Anchor = AnchorStyles.Left | AnchorStyles.Top;
            lblDescripcion.Margin = new Padding(0);
            lblDescripcion.Text = descripcion;
            lblDescripcion.Font = FuenteDescripcion;
            lblDescripcion.ForeColor = TextoSecundario;
            lblDescripcion.BackColor = Color.Transparent;

            return CrearTextos(lblTitulo, lblDescripcion);
        }

        private static Control CrearTextos(
            Control arriba,
            Control abajo)
        {
            TableLayoutPanel textos = new TableLayoutPanel();
            textos.Dock = DockStyle.Fill;
            textos.Margin = new Padding(0);
            textos.BackColor = Color.Transparent;
            textos.ColumnCount = 1;
            textos.RowCount = 2;
            textos.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            textos.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            textos.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));

            textos.Controls.Add(arriba, 0, 0);
            textos.Controls.Add(abajo, 0, 1);

            return textos;
        }

        private static Label CrearTituloSeccion(string texto)
        {
            Label titulo = new Label();

            titulo.Dock = DockStyle.Fill;
            titulo.Margin = new Padding(0);
            titulo.Text = texto;
            titulo.Font = FuenteSeccion;
            titulo.ForeColor = TextoOscuro;
            titulo.BackColor = Color.Transparent;
            titulo.TextAlign = ContentAlignment.MiddleLeft;

            return titulo;
        }

        /// <summary>Label que muestra un ícono de la fuente Segoe MDL2 Assets (código en hexadecimal, p. ej. E716).</summary>
        private static Label CrearIcono(
            string codigo,
            float tamano,
            Color color)
        {
            Label icono = new Label();

            icono.Text = char.ConvertFromUtf32(
                int.Parse(codigo, NumberStyles.HexNumber));
            icono.Font = new Font("Segoe MDL2 Assets", tamano);
            icono.ForeColor = color;
            icono.BackColor = Color.Transparent;

            return icono;
        }
    }
}
