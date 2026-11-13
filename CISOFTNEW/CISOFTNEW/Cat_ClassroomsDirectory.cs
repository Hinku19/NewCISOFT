using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace CISOFTNEW
{
    public partial class Cat_ClassroomsDirectory : UserControl
    {
        // Datos completos y datos que cumplen los filtros.
        private DataTable _todosLosSalones;
        private DataTable _salonesFiltrados;
        private bool _cargandoUbicaciones;

        private bool _limpiandoFiltros;
        private int _paginaActual = 1;
        private const int RegistrosPorPagina = 5;

        public event EventHandler BackRequested;

        public Cat_ClassroomsDirectory()
        {
            InitializeComponent();

            ConectarEventos();
            ConfigurarGrid();

            RedondearPanel(pnlFiltros, 14, Color.FromArgb(220, 230, 238));
            RedondearPanel(pnlTabla, 14, Color.FromArgb(220, 230, 238));
            RedondearPanel(pnlPaginacion, 14, Color.FromArgb(220, 230, 238));

            CargarUbicaciones();
            CargarSalones();

            cmbEstado.SelectedItem = "TODOS";
            txtBuscarSalon.Focus();
        }

        // Evita dejar eventos conectados dos veces si también se habían
        // seleccionado desde la ventana de propiedades del diseñador.
        private void ConectarEventos()
        {
            dgvSalones.CellPainting -= dgvSalones_CellPainting;
            dgvSalones.CellPainting += dgvSalones_CellPainting;

            dgvSalones.CellFormatting -= dgvSalones_CellFormatting;
            dgvSalones.CellFormatting += dgvSalones_CellFormatting;

            txtBuscarSalon.TextChanged -= txtBuscarSalon_TextChanged;
            txtBuscarSalon.TextChanged += txtBuscarSalon_TextChanged;

            cmbEstado.SelectedIndexChanged -= cmbEstado_SelectedIndexChanged;
            cmbEstado.SelectedIndexChanged += cmbEstado_SelectedIndexChanged;

            cmbEdificio.SelectedIndexChanged -= cmbEdificio_SelectedIndexChanged;
            cmbEdificio.SelectedIndexChanged += cmbEdificio_SelectedIndexChanged;

            btnLimpiarFiltros.Click -= btnLimpiarFiltros_Click;
            btnLimpiarFiltros.Click += btnLimpiarFiltros_Click;

            btnAnterior.Click -= btnAnterior_Click;
            btnAnterior.Click += btnAnterior_Click;

            btnSiguiente.Click -= btnSiguiente_Click;
            btnSiguiente.Click += btnSiguiente_Click;

            btnSalir.Click -= btnSalir_Click;
            btnSalir.Click += btnSalir_Click;
        }

        private void ConfigurarGrid()
        {
            dgvSalones.Dock = DockStyle.Fill;
            dgvSalones.ReadOnly = true;
            dgvSalones.AllowUserToAddRows = false;
            dgvSalones.AllowUserToDeleteRows = false;
            dgvSalones.AllowUserToResizeRows = false;
            dgvSalones.RowHeadersVisible = false;
            dgvSalones.ColumnHeadersVisible = true;
            dgvSalones.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvSalones.RowTemplate.Height = 58;
            dgvSalones.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            dgvSalones.GridColor = Color.FromArgb(219, 229, 236);
            dgvSalones.BackgroundColor = Color.White;
            dgvSalones.BorderStyle = BorderStyle.None;
            dgvSalones.EnableHeadersVisualStyles = false;

            dgvSalones.ColumnHeadersHeightSizeMode =
                DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            dgvSalones.ColumnHeadersHeight = 38;

            dgvSalones.ColumnHeadersDefaultCellStyle.BackColor =
                Color.FromArgb(14, 41, 72);
            dgvSalones.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            dgvSalones.ColumnHeadersDefaultCellStyle.Font =
                new Font("Segoe UI", 9F, FontStyle.Bold);
            dgvSalones.ColumnHeadersDefaultCellStyle.Alignment =
                DataGridViewContentAlignment.MiddleCenter;

            dgvSalones.DefaultCellStyle.BackColor = Color.White;
            dgvSalones.DefaultCellStyle.ForeColor =
                Color.FromArgb(19, 64, 116);
            dgvSalones.DefaultCellStyle.Font =
                new Font("Segoe UI", 9F, FontStyle.Bold);
            dgvSalones.DefaultCellStyle.Alignment =
                DataGridViewContentAlignment.MiddleCenter;
            dgvSalones.DefaultCellStyle.SelectionBackColor =
                Color.FromArgb(225, 238, 249);
            dgvSalones.DefaultCellStyle.SelectionForeColor =
                Color.FromArgb(19, 64, 116);

            dgvSalones.AlternatingRowsDefaultCellStyle.BackColor =
                Color.FromArgb(250, 252, 253);
        }

        // Aplica bordes redondeados al panel y dibuja su borde.
        private void RedondearPanel(Panel panel, int radio, Color colorBorde)
        {
            EventHandler actualizarForma = (sender, e) =>
            {
                Rectangle rect = panel.ClientRectangle;

                if (rect.Width < 2 || rect.Height < 2)
                    return;

                int r = Math.Min(
                    radio,
                    Math.Min(rect.Width, rect.Height) / 2);

                using (GraphicsPath path = CrearRectanguloRedondeado(rect, r))
                {
                    Region regionAnterior = panel.Region;
                    panel.Region = new Region(path);
                    regionAnterior?.Dispose();
                }

                panel.Invalidate();
            };

            panel.Resize += actualizarForma;

            panel.Paint += (sender, e) =>
            {
                Rectangle rect = panel.ClientRectangle;
                rect.Width -= 1;
                rect.Height -= 1;

                if (rect.Width < 2 || rect.Height < 2)
                    return;

                int r = Math.Min(
                    radio,
                    Math.Min(rect.Width, rect.Height) / 2);

                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

                using (GraphicsPath path = CrearRectanguloRedondeado(rect, r))
                using (Pen pen = new Pen(colorBorde, 1))
                {
                    e.Graphics.DrawPath(pen, path);
                }
            };

            actualizarForma(panel, EventArgs.Empty);
        }

        private GraphicsPath CrearRectanguloRedondeado(
            Rectangle rect,
            int radio)
        {
            int diametro = radio * 2;
            GraphicsPath path = new GraphicsPath();

            path.AddArc(rect.X, rect.Y, diametro, diametro, 180, 90);
            path.AddArc(
                rect.Right - diametro,
                rect.Y,
                diametro,
                diametro,
                270,
                90);
            path.AddArc(
                rect.Right - diametro,
                rect.Bottom - diametro,
                diametro,
                diametro,
                0,
                90);
            path.AddArc(
                rect.X,
                rect.Bottom - diametro,
                diametro,
                diametro,
                90,
                90);

            path.CloseFigure();
            return path;
        }

        private void btnSalir_Click(object sender, EventArgs e)
        {
            BackRequested?.Invoke(this, EventArgs.Empty);
        }

        // Consulta una sola fila por salón. Los recursos se concatenan
        // y el conteo de grupos se calcula por separado.
        private void CargarSalones()
        {
            const string sql = @"
                SELECT
                    c.ClassroomId AS ClassroomId,
                    cu.UbicationId AS UbicationId,
                    c.ClassroomDescription AS Salon,
                    cu.UbicationDescription AS Ubicacion,
                    c.Capacity AS Capacidad,

                    ISNULL(
                        STUFF((
                            SELECT DISTINCT N' | ' + cr2.ResourceDescription
                            FROM dbo.ClassroomsDetails AS cd2
                            INNER JOIN dbo.ClassroomsResources AS cr2
                                ON cr2.ResourceId = cd2.ResourceId
                            WHERE cd2.ClassroomId = c.ClassroomId
                            FOR XML PATH(''), TYPE
                        ).value('.', 'NVARCHAR(MAX)'), 1, 3, ''),
                        N'Sin recursos'
                    ) AS Recursos,

                    (
                        SELECT COUNT(*)
                        FROM dbo.[Groups] AS g
                        WHERE g.ClassroomId = c.ClassroomId
                    ) AS GruposAsignados,

                    c.Avaliable AS Estado

                FROM dbo.Classrooms AS c
                LEFT JOIN dbo.ClassroomsUbication AS cu
                    ON cu.UbicationId = c.UbicationId
                ORDER BY c.ClassroomDescription;";

            try
            {
                DataSet ds =
                    CISOFTDataOperations.Database.DataOperations.GetData(
                        CISOFTDataOperations.Database.Connection.NewCiSoft(),
                        sql);

                if (ds == null || ds.Tables.Count == 0)
                {
                    _todosLosSalones = null;
                    _salonesFiltrados = null;
                    MostrarPaginaActual();
                    return;
                }

                // Guarda el resultado completo; después se aplican filtros
                // y paginación sobre esta tabla.
                _todosLosSalones = ds.Tables[0];
                _paginaActual = 1;

                AplicarFiltroSalones();
            }
            catch (Exception ex)
            {
                _todosLosSalones = null;
                _salonesFiltrados = null;
                MostrarPaginaActual();

                MessageBox.Show(
                    "No se pudieron cargar los salones: " + ex.Message,
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void CargarUbicaciones()
        {
            const string sql = @"
        SELECT UbicationId, UbicationDescription
        FROM dbo.ClassroomsUbication
        WHERE IsActive = 1
        ORDER BY UbicationDescription;";

            try
            {
                DataSet ds =
                    CISOFTDataOperations.Database.DataOperations.GetData(
                        CISOFTDataOperations.Database.Connection.NewCiSoft(),
                        sql);

                if (ds == null || ds.Tables.Count == 0)
                    return;

                DataTable ubicaciones = ds.Tables[0].Copy();

                // La opción 0 representa todas las ubicaciones.
                DataRow todas = ubicaciones.NewRow();
                todas["UbicationId"] = 0;
                todas["UbicationDescription"] = "Todas";
                ubicaciones.Rows.InsertAt(todas, 0);

                foreach (DataRow fila in ubicaciones.Rows)
                {
                    fila["UbicationDescription"] =
                        Convert.ToString(fila["UbicationDescription"]).ToUpperInvariant();
                }

                _cargandoUbicaciones = true;

                cmbEdificio.DataSource = null;
                cmbEdificio.DisplayMember = "UbicationDescription";
                cmbEdificio.ValueMember = "UbicationId";
                cmbEdificio.DataSource = ubicaciones;
                cmbEdificio.SelectedValue = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "No se pudieron cargar las ubicaciones: " + ex.Message,
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _cargandoUbicaciones = false;
            }
        }



        private int ObtenerUbicacionSeleccionada()
        {
            object valor = cmbEdificio.SelectedValue;

            if (valor == null || valor is DataRowView)
                return 0;

            int id;
            return int.TryParse(Convert.ToString(valor), out id) ? id : 0;
        }

        private void cmbEdificio_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (!_cargandoUbicaciones && !_limpiandoFiltros)
                AplicarFiltroSalones();
        }

        // Aplica la búsqueda por salón y el filtro numérico de Estado.
        private void AplicarFiltroSalones()
        {
            if (_todosLosSalones == null)
            {
                _salonesFiltrados = null;
                MostrarPaginaActual();
                return;
            }

            string busqueda = (txtBuscarSalon.Text ?? "").Trim();

            // 0 representa "Todas" en cmbEdificio.
            int ubicacionSeleccionada = ObtenerUbicacionSeleccionada();

            // cmbEstado debe tener: Todos, Disponible, Ocupado, Mantenimiento.
            string estadoSeleccionado = (cmbEstado.Text ?? "TODOS")
                .Trim()
                .ToUpperInvariant();

            _salonesFiltrados = _todosLosSalones.Clone();

            foreach (DataRow fila in _todosLosSalones.Rows)
            {
                string salon = Convert.ToString(fila["Salon"]) ?? "";
                string edificio = Convert.ToString(fila["Ubicacion"]) ?? "";
                string recursos = Convert.ToString(fila["Recursos"]) ?? "";

                bool coincideTexto =
                    string.IsNullOrWhiteSpace(busqueda) ||
                    salon.IndexOf(busqueda, StringComparison.CurrentCultureIgnoreCase) >= 0 ||
                    edificio.IndexOf(busqueda, StringComparison.CurrentCultureIgnoreCase) >= 0 ||
                    recursos.IndexOf(busqueda, StringComparison.CurrentCultureIgnoreCase) >= 0;

                int idUbicacionFila = fila.IsNull("UbicationId")
                    ? 0
                    : Convert.ToInt32(fila["UbicationId"]);

                bool coincideUbicacion =
                    ubicacionSeleccionada == 0 ||
                    idUbicacionFila == ubicacionSeleccionada;

                int estado = ObtenerCodigoEstado(fila["Estado"]);

                bool coincideEstado =
                    estadoSeleccionado == "" ||
                    estadoSeleccionado == "TODOS" ||
                    (estadoSeleccionado == "DISPONIBLE" && estado == 1) ||
                    (estadoSeleccionado == "OCUPADO" && estado == 2) ||
                    (estadoSeleccionado == "MANTENIMIENTO" && estado == 3);

                if (coincideTexto && coincideUbicacion && coincideEstado)
                    _salonesFiltrados.ImportRow(fila);
            }

            _paginaActual = 1;
            MostrarPaginaActual();
        }

        private int ObtenerCodigoEstado(object valor)
        {
            if (valor == null || valor == DBNull.Value)
                return 0;

            if (valor is bool)
                return (bool)valor ? 1 : 0;

            int estado;
            return int.TryParse(Convert.ToString(valor), out estado)
                ? estado
                : 0;
        }

        // Enlaza solo las filas de la página actual.
        private void MostrarPaginaActual()
        {
            if (_salonesFiltrados == null)
            {
                dgvSalones.DataSource = null;
                PrepararColumnasVisuales();
                EstilizarGrid();
                ActualizarPiePagina(0, 0, 0);

                btnPaginaActual.Text = "0";
                btnAnterior.Enabled = false;
                btnSiguiente.Enabled = false;
                return;
            }

            int total = _salonesFiltrados.Rows.Count;
            int totalPaginas = (int)Math.Ceiling(
                total / (double)RegistrosPorPagina);

            if (totalPaginas == 0)
                _paginaActual = 1;
            else
                _paginaActual = Math.Max(
                    1,
                    Math.Min(_paginaActual, totalPaginas));

            int inicioIndice = (_paginaActual - 1) * RegistrosPorPagina;
            int finIndice = Math.Min(
                inicioIndice + RegistrosPorPagina,
                total);

            DataTable pagina = _salonesFiltrados.Clone();

            for (int i = inicioIndice; i < finIndice; i++)
                pagina.ImportRow(_salonesFiltrados.Rows[i]);

            dgvSalones.DataSource = pagina;

            PrepararColumnasVisuales();
            EstilizarGrid();

            btnPaginaActual.Text = totalPaginas == 0
                ? "0"
                : _paginaActual.ToString();

            int desde = total == 0 ? 0 : inicioIndice + 1;
            ActualizarPiePagina(desde, finIndice, total);

            btnAnterior.Enabled = _paginaActual > 1;
            btnSiguiente.Enabled = _paginaActual < totalPaginas;
        }

        // Configura la columna de icono y las columnas generadas desde la consulta.
        private void PrepararColumnasVisuales()
        {
            if (!dgvSalones.Columns.Contains("Icono"))
            {
                dgvSalones.Columns.Insert(
                    0,
                    new DataGridViewImageColumn
                    {
                        Name = "Icono",
                        HeaderText = "",
                        ImageLayout = DataGridViewImageCellLayout.Zoom,
                        AutoSizeMode = DataGridViewAutoSizeColumnMode.None,
                        Width = 48,
                        MinimumWidth = 48,
                        ReadOnly = true,
                        Resizable = DataGridViewTriState.False,
                        SortMode = DataGridViewColumnSortMode.NotSortable
                    });
            }

            DataGridViewColumn columnaIcono = dgvSalones.Columns["Icono"];
            columnaIcono.DisplayIndex = 0;
            columnaIcono.AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
            columnaIcono.Width = 48;
            columnaIcono.MinimumWidth = 48;
            columnaIcono.DefaultCellStyle.Alignment =
                DataGridViewContentAlignment.MiddleCenter;

            if (!dgvSalones.Columns.Contains("Accion"))
            {
                dgvSalones.Columns.Add(new DataGridViewButtonColumn
                {
                    Name = "Accion",
                    HeaderText = "Acción",
                    UseColumnTextForButtonValue = false,
                    AutoSizeMode = DataGridViewAutoSizeColumnMode.None,
                    Width = 52,
                    FlatStyle = FlatStyle.Flat,
                    SortMode = DataGridViewColumnSortMode.NotSortable
                });
            }
        }

        private void EstilizarGrid()
        {
            dgvSalones.AutoSizeColumnsMode =
                DataGridViewAutoSizeColumnsMode.Fill;

            // Conserva ClassroomId en los datos, pero no lo muestra.
            if (dgvSalones.Columns.Contains("ClassroomId"))
                dgvSalones.Columns["ClassroomId"].Visible = false;

            // Conserva UbicationId en los datos, pero no lo muestra.
            if (dgvSalones.Columns.Contains("UbicationId"))
                dgvSalones.Columns["UbicationId"].Visible = false;

            // La columna de icono queda fija; las demás se reparten el espacio.
            if (dgvSalones.Columns.Contains("Icono"))
            {
                dgvSalones.Columns["Icono"].AutoSizeMode =
                    DataGridViewAutoSizeColumnMode.None;
                dgvSalones.Columns["Icono"].Width = 48;
            }

            ConfigurarColumna("Salon", "Salón", 17);
            ConfigurarColumna("Ubicacion", "Edificio / ubicación", 14);
            ConfigurarColumna("Capacidad", "Capacidad", 8);
            ConfigurarColumna("Recursos", "Recursos", 35);
            ConfigurarColumna("GruposAsignados", "Grupos asignados", 13);
            ConfigurarColumna("Estado", "Estado", 13);

            foreach (DataGridViewColumn columna in dgvSalones.Columns)
            {
                columna.HeaderCell.Style.Alignment =
                    DataGridViewContentAlignment.MiddleCenter;

                if (columna.Name != "Recursos")
                {
                    columna.DefaultCellStyle.Alignment =
                        DataGridViewContentAlignment.MiddleCenter;
                }
            }

            // Altura suficiente para que las etiquetas de recursos no invadan
            // la fila siguiente si se distribuyen en tres líneas.
            dgvSalones.RowTemplate.Height = 76;

            foreach (DataGridViewRow fila in dgvSalones.Rows)
                fila.Height = 76;
        }

        private void ConfigurarColumna(
            string nombre,
            string encabezado,
            float fillWeight)
        {
            if (!dgvSalones.Columns.Contains(nombre))
                return;

            DataGridViewColumn columna = dgvSalones.Columns[nombre];
            columna.HeaderText = encabezado;
            columna.FillWeight = fillWeight;
        }

        private void ActualizarPiePagina(int desde, int hasta, int total)
        {
            lblResumen.Text = string.Format(
                "Mostrando {0}–{1} de {2} salones",
                desde,
                hasta,
                total);
        }

        private void btnAnterior_Click(object sender, EventArgs e)
        {
            if (_paginaActual > 1)
            {
                _paginaActual--;
                MostrarPaginaActual();
            }
        }

        private void btnLimpiarFiltros_Click(object sender, EventArgs e)
        {
            _limpiandoFiltros = true;

            try
            {
                txtBuscarSalon.Clear();
                cmbEdificio.SelectedValue = 0;

                // Busca TODOS aunque la opción esté escrita como "Todos".
                for (int i = 0; i < cmbEstado.Items.Count; i++)
                {
                    string texto = cmbEstado
                        .GetItemText(cmbEstado.Items[i])
                        .Trim();

                    if (texto.Equals("TODOS", StringComparison.OrdinalIgnoreCase))
                    {
                        cmbEstado.SelectedIndex = i;
                        break;
                    }
                }
            }
            finally
            {
                _limpiandoFiltros = false;
            }

            _paginaActual = 1;
            AplicarFiltroSalones();
            txtBuscarSalon.Focus();
        }
        private void btnSiguiente_Click(object sender, EventArgs e)
        {
            if (_salonesFiltrados == null)
                return;

            int totalPaginas = (int)Math.Ceiling(
                _salonesFiltrados.Rows.Count /
                (double)RegistrosPorPagina);

            if (_paginaActual < totalPaginas)
            {
                _paginaActual++;
                MostrarPaginaActual();
            }
        }

        private void txtBuscarSalon_TextChanged(object sender, EventArgs e)
        {
            if (!_limpiandoFiltros)
                AplicarFiltroSalones();
        }

        private void cmbEstado_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (!_limpiandoFiltros)
                AplicarFiltroSalones();
        }

        // Asigna el icono a cada fila.
        private void dgvSalones_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 ||
                !dgvSalones.Columns.Contains("Icono") ||
                e.ColumnIndex != dgvSalones.Columns["Icono"].Index)
            {
                return;
            }

            e.Value = Resource.Resources.IconoSalonClases;
            e.FormattingApplied = true;
        }

        private void DibujarLapiz(Graphics g, Rectangle celda)
        {
            int centroX = celda.Left + celda.Width / 2;
            int centroY = celda.Top + celda.Height / 2;

            using (Pen lapiz = new Pen(Color.FromArgb(19, 64, 116), 2f))
            {
                lapiz.StartCap = LineCap.Round;
                lapiz.EndCap = LineCap.Round;
                lapiz.LineJoin = LineJoin.Round;

                GraphicsState estadoAnterior = g.Save();

                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TranslateTransform(centroX, centroY);
                g.RotateTransform(-45);

                // Punta, cuerpo y tapa del lápiz.
                Point[] punta =
                {
            new Point(-13, 0),
            new Point(-8, -3),
            new Point(-8, 3)
        };

                g.DrawPolygon(lapiz, punta);
                g.DrawRectangle(lapiz, -8, -3, 18, 6);
                g.DrawLine(lapiz, 7, -3, 7, 3);

                g.Restore(estadoAnterior);
            }
        }

        // Dibuja las etiquetas de Estado y Recursos dentro de sus celdas.
        private void dgvSalones_CellPainting(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0)
                return;

            string nombreColumna = dgvSalones.Columns[e.ColumnIndex].Name;

            if (nombreColumna == "Accion")
            {
                e.PaintBackground(e.CellBounds, true);
                e.Paint(e.CellBounds, DataGridViewPaintParts.Border);

                DibujarLapiz(e.Graphics, e.CellBounds);

                e.Handled = true;
                return;
            }

            if (nombreColumna == "Estado")
            {
                e.PaintBackground(e.CellBounds, true);
                e.Paint(e.CellBounds, DataGridViewPaintParts.Border);

                int estado = ObtenerCodigoEstado(e.Value);
                DibujarEtiquetaEstado(
                    e.Graphics,
                    e.CellBounds,
                    estado);

                e.Handled = true;
                return;
            }

            if (nombreColumna != "Recursos")
                return;

            e.PaintBackground(e.CellBounds, true);
            e.Paint(e.CellBounds, DataGridViewPaintParts.Border);

            string valor = Convert.ToString(e.FormattedValue);

            if (string.IsNullOrWhiteSpace(valor) ||
                valor == "Sin recursos")
            {
                TextRenderer.DrawText(
                    e.Graphics,
                    string.IsNullOrWhiteSpace(valor)
                        ? "Sin recursos"
                        : valor,
                    dgvSalones.Font,
                    e.CellBounds,
                    Color.Gray,
                    TextFormatFlags.Left |
                    TextFormatFlags.VerticalCenter |
                    TextFormatFlags.NoPadding);

                e.Handled = true;
                return;
            }

            DibujarEtiquetasRecursos(e, valor);
            e.Handled = true;
        }

        private void DibujarEtiquetasRecursos(
            DataGridViewCellPaintingEventArgs e,
            string valor)
        {
            string[] recursos = valor.Split('|');

            int altoEtiqueta = 22;
            int espacioHorizontal = 6;
            int espacioVertical = 3;
            int margen = 8;
            int limiteDerecho = e.CellBounds.Right - margen;
            int anchoUtil = e.CellBounds.Width - margen * 2;

            var etiquetas = new List<string>();
            var anchos = new List<int>();
            var lineas = new List<int>();

            int x = e.CellBounds.Left + margen;
            int linea = 0;

            foreach (string recurso in recursos)
            {
                string texto = recurso.Trim();

                if (texto.Length == 0)
                    continue;

                int ancho = (int)Math.Ceiling(
                    e.Graphics.MeasureString(
                        texto,
                        dgvSalones.Font).Width) + 18;

                ancho = Math.Min(ancho, anchoUtil);

                if (x > e.CellBounds.Left + margen &&
                    x + ancho > limiteDerecho)
                {
                    linea++;
                    x = e.CellBounds.Left + margen;
                }

                etiquetas.Add(texto);
                anchos.Add(ancho);
                lineas.Add(linea);

                x += ancho + espacioHorizontal;
            }

            if (etiquetas.Count == 0)
                return;

            int numeroLineas = linea + 1;
            int altoTotal = numeroLineas * altoEtiqueta
                          + (numeroLineas - 1) * espacioVertical;

            int yInicial = e.CellBounds.Top
                         + (e.CellBounds.Height - altoTotal) / 2;

            x = e.CellBounds.Left + margen;
            int lineaActual = 0;

            for (int i = 0; i < etiquetas.Count; i++)
            {
                if (lineas[i] != lineaActual)
                {
                    lineaActual = lineas[i];
                    x = e.CellBounds.Left + margen;
                }

                int y = yInicial
                      + lineaActual * (altoEtiqueta + espacioVertical);

                Rectangle rect = new Rectangle(
                    x,
                    y,
                    anchos[i],
                    altoEtiqueta);

                DibujarEtiquetaRecurso(
                    e.Graphics,
                    rect,
                    etiquetas[i]);

                x += anchos[i] + espacioHorizontal;
            }
        }

        private void DibujarEtiquetaRecurso(
            Graphics g,
            Rectangle rect,
            string texto)
        {
            int diametro = rect.Height;

            using (GraphicsPath ruta = new GraphicsPath())
            using (SolidBrush fondo = new SolidBrush(
                Color.FromArgb(234, 243, 251)))
            using (Pen borde = new Pen(
                Color.FromArgb(181, 203, 224)))
            {
                ruta.AddArc(
                    rect.Left,
                    rect.Top,
                    diametro,
                    diametro,
                    90,
                    180);
                ruta.AddArc(
                    rect.Right - diametro,
                    rect.Top,
                    diametro,
                    diametro,
                    270,
                    180);
                ruta.CloseFigure();

                SmoothingMode modoAnterior = g.SmoothingMode;
                g.SmoothingMode = SmoothingMode.AntiAlias;

                g.FillPath(fondo, ruta);
                g.DrawPath(borde, ruta);

                TextRenderer.DrawText(
                    g,
                    texto,
                    dgvSalones.Font,
                    rect,
                    Color.FromArgb(19, 64, 116),
                    TextFormatFlags.HorizontalCenter |
                    TextFormatFlags.VerticalCenter |
                    TextFormatFlags.EndEllipsis |
                    TextFormatFlags.NoPadding);

                g.SmoothingMode = modoAnterior;
            }
        }

        private void DibujarEtiquetaEstado(
            Graphics g,
            Rectangle celda,
            int estado)
        {
            string texto;
            Color fondo;
            Color borde;
            Color letras;
            Color punto;

            switch (estado)
            {
                case 1:
                    texto = "Disponible";
                    fondo = Color.FromArgb(230, 248, 235);
                    borde = Color.FromArgb(190, 232, 201);
                    letras = Color.FromArgb(22, 125, 57);
                    punto = Color.FromArgb(25, 164, 73);
                    break;

                case 2:
                    texto = "Ocupado";
                    fondo = Color.FromArgb(255, 237, 237);
                    borde = Color.FromArgb(255, 190, 190);
                    letras = Color.FromArgb(194, 37, 37);
                    punto = Color.FromArgb(220, 38, 38);
                    break;

                case 3:
                    texto = "Mantenimiento";
                    fondo = Color.FromArgb(255, 247, 224);
                    borde = Color.FromArgb(246, 218, 135);
                    letras = Color.FromArgb(157, 102, 0);
                    punto = Color.FromArgb(230, 164, 0);
                    break;

                default:
                    texto = "Sin estado";
                    fondo = Color.FromArgb(240, 243, 247);
                    borde = Color.FromArgb(210, 218, 228);
                    letras = Color.FromArgb(90, 105, 120);
                    punto = Color.FromArgb(120, 135, 150);
                    break;
            }

            using (Font fuente = new Font(
                "Segoe UI",
                8F,
                FontStyle.Regular))
            using (GraphicsPath forma = new GraphicsPath())
            using (SolidBrush brochaFondo = new SolidBrush(fondo))
            using (Pen plumaBorde = new Pen(borde))
            using (SolidBrush brochaPunto = new SolidBrush(punto))
            {
                Size medida = TextRenderer.MeasureText(
                    texto,
                    fuente,
                    Size.Empty,
                    TextFormatFlags.NoPadding);

                int alto = 23;
                int ancho = Math.Min(
                    medida.Width + 34,
                    celda.Width - 8);

                Rectangle etiqueta = new Rectangle(
                    celda.Left + (celda.Width - ancho) / 2,
                    celda.Top + (celda.Height - alto) / 2,
                    ancho,
                    alto);

                int diametro = alto;

                forma.AddArc(
                    etiqueta.Left,
                    etiqueta.Top,
                    diametro,
                    diametro,
                    90,
                    180);
                forma.AddArc(
                    etiqueta.Right - diametro,
                    etiqueta.Top,
                    diametro,
                    diametro,
                    270,
                    180);
                forma.CloseFigure();

                SmoothingMode modoAnterior = g.SmoothingMode;
                g.SmoothingMode = SmoothingMode.AntiAlias;

                g.FillPath(brochaFondo, forma);
                g.DrawPath(plumaBorde, forma);

                int puntoTamaño = 8;
                int puntoX = etiqueta.Left + 8;
                int puntoY = etiqueta.Top + (alto - puntoTamaño) / 2;

                g.FillEllipse(
                    brochaPunto,
                    puntoX,
                    puntoY,
                    puntoTamaño,
                    puntoTamaño);

                Rectangle areaTexto = new Rectangle(
                    puntoX + puntoTamaño + 5,
                    etiqueta.Top,
                    etiqueta.Width - 25,
                    etiqueta.Height);

                TextRenderer.DrawText(
                    g,
                    texto,
                    fuente,
                    areaTexto,
                    letras,
                    TextFormatFlags.Left |
                    TextFormatFlags.VerticalCenter |
                    TextFormatFlags.EndEllipsis |
                    TextFormatFlags.NoPadding);

                g.SmoothingMode = modoAnterior;
            }
        }

        //private void dgvSalones_CellClick(object sender, DataGridViewCellEventArgs e)
        //{
        //    if (e.RowIndex < 0 || dgvSalones.Columns[e.ColumnIndex].Name != "Accion")
        //    {
        //        return;
        //    }

        //    using (var ventana = new Form())
        //    {
        //        var pantalla = new Cat_ClassroomsUpdate
        //        {
        //            Dock = DockStyle.Fill,
        //        };

        //        ventana.Controls.Add(pantalla);
        //        ventana.FormBorderStyle = FormBorderStyle.None;
        //        ventana.ClientSize = new Size(954, 724);
        //        ventana.FormBorderColor = Color.FromArgb(19, 64, 116);
        //        ventana.StartPosition = FormStartPosition.CenterParent;
        //        ventana.ShowInTaskbar = false;

        //        ventana.FormClosed += (s, args) => CargarSalones();

        //        ventana.ShowDialog(this.FindForm());
        //    }
        //}

        private void dgvSalones_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || dgvSalones.Columns[e.ColumnIndex].Name != "Accion")
            {
                return;
            }

            int classroomId = Convert.ToInt32(
                dgvSalones.Rows[e.RowIndex].Cells["ClassroomId"].Value);

            using (var ventana = new Form())
            {
                var editor = new Cat_ClassroomsUpdate
                {
                    Dock = DockStyle.Fill
                };

                editor.PrepararParaEditarSalon(classroomId);
                ventana.FormBorderStyle = FormBorderStyle.None;
                ventana.BackColor = Color.FromArgb(19, 64, 116);
                ventana.Padding = new Padding(2);
                ventana.ClientSize = new Size(904, 716);
                ventana.StartPosition = FormStartPosition.CenterParent;
                ventana.ShowInTaskbar = false;

                // Carga los datos del salón elegido en la fila.
                ventana.Controls.Add(editor);
                editor.CargarSalon(classroomId);

                if (ventana.ShowDialog(FindForm()) == DialogResult.OK)
                    CargarSalones();
            }
        }

        private void btnAgregar_Click(object sender, EventArgs e)
        {
            using (var ventana = new Form())
            {
                var editor = new Cat_ClassroomsUpdate
                {
                    Dock = DockStyle.Fill
                };

                ventana.FormBorderStyle = FormBorderStyle.None;
                ventana.BackColor = Color.FromArgb(19, 64, 116);
                ventana.Padding = new Padding(2);
                ventana.ClientSize = new Size(904, 716);
                ventana.StartPosition = FormStartPosition.CenterParent;
                ventana.ShowInTaskbar = false;

                ventana.Controls.Add(editor);

                editor.PrepararParaNuevoSalon();

                if (ventana.ShowDialog(FindForm()) == DialogResult.OK)
                    CargarSalones();
            }
        }
    }
}

/*
CAMBIOS REALIZADOS:
- Guardé el resultado de SQL en _todosLosSalones y dejé que filtros y páginas alimenten el grid.
- Corregí el filtro de Estado para comparar los valores TINYINT 1, 2 y 3.
- Hice que la búsqueda y el filtro de estado reinicien la paginación.
- Corregí el cálculo del botón Siguiente para usar los resultados filtrados.
- Corregí el texto del pie de página para que diga “salones”.
- Quité la validación duplicada de fila y columna en CellPainting.
- Separé la configuración del grid, columnas, filtros y dibujo de etiquetas en métodos.
- Dejé el ancho del icono fijo y agregué una sola conexión para cada evento.
*/