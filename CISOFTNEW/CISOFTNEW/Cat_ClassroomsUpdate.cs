using Guna.UI2.WinForms;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

namespace CISOFTNEW
{
    public partial class Cat_ClassroomsUpdate : UserControl
    {

        private int _classroomId;

        public Cat_ClassroomsUpdate()
        {
            InitializeComponent();

            CargarEstados();
            CargarUbicaciones();
            CargarRecursos();
        }

        private void CargarRecursos()
        {
            const string sql = @"SELECT ResourceId, ResourceDescription
                               FROM dbo.ClassroomsResources ORDER BY ResourceDescription;";

            try
            {
                DataSet ds =
                    CISOFTDataOperations.Database.DataOperations.GetData(
                        CISOFTDataOperations.Database.Connection.NewCiSoft(),
                        sql);

                if (ds == null || ds.Tables.Count == 0)
                {
                    cmbRecursos.DataSource = null;
                    return;
                }

                cmbRecursos.DataSource = ds.Tables[0];
                cmbRecursos.DisplayMember = "ResourceDescription";
                cmbRecursos.ValueMember = "ResourceId";
                cmbRecursos.SelectedIndex = -1;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "No se pudieron cargar los recursos: " + ex.Message,
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void AgregarGloboRecurso(int resourceId, string descripcion)
        {
            if (resourceId <= 0 || string.IsNullOrWhiteSpace(descripcion))
                return;

            // No agregar el mismo recurso más de una vez.
            if (!_idsRecursosSeleccionados.Add(resourceId))
                return;

            string texto = descripcion.Trim() + "   ×";

            var globo = new Guna2Button
            {
                Name = "recurso_" + resourceId,
                Text = texto,
                Tag = resourceId,
                Width = TextRenderer.MeasureText(texto, cmbRecursos.Font).Width + 24,
                Height = 30,
                Margin = new Padding(4),
                BorderRadius = 15,
                BorderThickness = 1,
                FillColor = Color.FromArgb(234, 243, 251),
                BorderColor = Color.FromArgb(181, 203, 224),
                ForeColor = _colorAzul,
                Font = cmbRecursos.Font,
                TextAlign = HorizontalAlignment.Center
            };

            // Al hacer clic en la etiqueta, quita el recurso de la selección.
            globo.Click += (sender, e) =>
            {
                var boton = (Guna2Button)sender;
                int id = Convert.ToInt32(boton.Tag);

                _idsRecursosSeleccionados.Remove(id);
                flpRecursosAsignados.Controls.Remove(boton);
                boton.Dispose();
            };

            flpRecursosAsignados.Controls.Add(globo);
        }

        private void CargarEstados()
        {
            DataTable estados = new DataTable();
            estados.Columns.Add("Codigo", typeof(byte));
            estados.Columns.Add("Descripcion", typeof(string));

            estados.Rows.Add((byte)1, "Disponible");
            estados.Rows.Add((byte)2, "Ocupado");
            estados.Rows.Add((byte)3, "Mantenimiento");

            cmbEstatus.DataSource = estados;
            cmbEstatus.DisplayMember = "Descripcion";
            cmbEstatus.ValueMember = "Codigo";
            cmbEstatus.SelectedIndex = -1;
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
                {
                    cmbUbicacion.DataSource = null;
                    return;
                }

                cmbUbicacion.DataSource = ds.Tables[0];
                cmbUbicacion.DisplayMember = "UbicationDescription";
                cmbUbicacion.ValueMember = "UbicationId";
                cmbUbicacion.SelectedIndex = -1;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "No se pudieron cargar las ubicaciones: " + ex.Message,
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        public void CargarSalon(int classroomId)
        {
            _classroomId = classroomId;

            string sql = string.Format(@"
        SELECT
            ClassroomId,
            ClassroomDescription,
            UbicationId,
            Capacity,
            Avaliable
        FROM dbo.Classrooms
        WHERE ClassroomId = {0};",
                classroomId);

            DataSet ds =
                CISOFTDataOperations.Database.DataOperations.GetData(
                    CISOFTDataOperations.Database.Connection.NewCiSoft(),
                    sql);

            if (ds == null ||
                ds.Tables.Count == 0 ||
                ds.Tables[0].Rows.Count == 0)
            {
                MessageBox.Show("No se encontró el salón seleccionado.");
                return;
            }

            DataRow salon = ds.Tables[0].Rows[0];

            txtSalon.Text =
                Convert.ToString(salon["ClassroomDescription"]);

            txtCapacidad.Text =
                Convert.ToString(salon["Capacity"]);

            // El combo debe tener cargadas sus ubicaciones antes de asignar el ID.
            cmbUbicacion.SelectedValue =
                Convert.ToInt32(salon["UbicationId"]);

            SeleccionarEstado(
                Convert.ToInt32(salon["Avaliable"]));

            CargarRecursosAsignados(classroomId);
        }

        private void SeleccionarEstado(int codigo)
        {
            cmbEstatus.SelectedValue = Convert.ToByte(codigo);
        }

        private void CargarRecursosAsignados(int classroomId)
        {
            string sql = string.Format(@"
        SELECT cr.ResourceId, cr.ResourceDescription
        FROM dbo.ClassroomsDetails AS cd
        INNER JOIN dbo.ClassroomsResources AS cr
            ON cr.ResourceId = cd.ResourceId
        WHERE cd.ClassroomId = {0}
        ORDER BY cr.ResourceDescription;",
                classroomId);

            DataSet ds =
                CISOFTDataOperations.Database.DataOperations.GetData(
                    CISOFTDataOperations.Database.Connection.NewCiSoft(),
                    sql);

            _idsRecursosSeleccionados.Clear();
            flpRecursosAsignados.Controls.Clear();

            if (ds == null || ds.Tables.Count == 0)
                return;

            foreach (DataRow recurso in ds.Tables[0].Rows)
            {
                int resourceId = Convert.ToInt32(recurso["ResourceId"]);
                string descripcion =
                    Convert.ToString(recurso["ResourceDescription"]);

                AgregarGloboRecurso(resourceId, descripcion);
            }
        }

        private readonly HashSet<int> _idsRecursosSeleccionados = new HashSet<int>();

        private readonly Color _colorAzul = Color.FromArgb(19, 64, 116);

        private void btnAgregar_Click(object sender, EventArgs e)
        {
            if (cmbRecursos.SelectedValue == null ||
                cmbRecursos.SelectedValue is DataRowView)
            {
                return;
            }

            int resourceId = Convert.ToInt32(cmbRecursos.SelectedValue);
            string descripcion = cmbRecursos.Text.Trim();

            AgregarGloboRecurso(resourceId, descripcion);

            cmbRecursos.SelectedIndex = -1;
        }

        public void PrepararParaEditarSalon(int classroomId)
        {
            lblTitulo.Text = "Editar salón";
            CargarSalon(classroomId);
        }

        public void PrepararParaNuevoSalon()
        {
            _classroomId = 0; // Usa aquí la variable que ya tienes declarada.

            lblTitulo.Text = "Agregar salón";
            txtSalon.Clear();
            txtCapacidad.Clear();

            cmbUbicacion.SelectedIndex = -1;
            cmbEstatus.SelectedIndex = -1;

            _idsRecursosSeleccionados.Clear();
            flpRecursosAsignados.Controls.Clear();

            cmbRecursos.SelectedIndex = -1;
        }

        private void btnCancelar_Click(object sender, EventArgs e)
        {
            this.FindForm()?.Close();
        }

        //private int? _classroomId; // null para nuevo; ID para actualizar

        private DataTable CrearTablaRecursos()
        {
            var tabla = new DataTable();
            tabla.Columns.Add("ResourceId", typeof(int));

            foreach (int resourceId in _idsRecursosSeleccionados)
                tabla.Rows.Add(resourceId);

            return tabla;
        }

        private void btnAplicar_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtSalon.Text))
            {
                MessageBox.Show("Escribe el nombre del salón.");
                txtSalon.Focus();
                return;
            }

            if (!int.TryParse(txtCapacidad.Text.Trim(), out int capacidad) ||
                capacidad <= 0)
            {
                MessageBox.Show("Ingresa una capacidad válida, mayor que cero.");
                txtCapacidad.Focus();
                return;
            }

            if (cmbUbicacion.SelectedValue == null ||
                !int.TryParse(Convert.ToString(cmbUbicacion.SelectedValue), out int ubicacionId))
            {
                MessageBox.Show("Selecciona una ubicación.");
                cmbUbicacion.Focus();
                return;
            }

            if (cmbEstatus.SelectedValue == null ||
                !byte.TryParse(Convert.ToString(cmbEstatus.SelectedValue), out byte estado))
            {
                MessageBox.Show("Selecciona un estado.");
                cmbEstatus.Focus();
                return;
            }

            // Verifica que la lista de recursos tenga el tipo de tabla
            // dbo.ResourceIdList en la base NEWCISOFT.
            var parametroRecursos = new SqlParameter("@Resources", SqlDbType.Structured)
            {
                TypeName = "dbo.ResourceIdList",
                Value = CrearTablaRecursos()
            };

            try
            {
                // Sustituye este bloque por el método de tu capa de datos
                // que ejecuta un procedimiento y devuelve un DataSet.
                DataSet ds = CISOFTDataOperations.Database.DataOperations
                    .ExecuteProcedure(
                        CISOFTDataOperations.Database.Connection.NewCiSoft(),
                        "dbo.NewCiSoft_ClassroomUpdate_Insert",
                        new SqlParameter[]
                        {
                    new SqlParameter("@ClassroomId", SqlDbType.Int)
                    {
                        Value = _classroomId == 0
                            ? (object)DBNull.Value
                            : _classroomId
                    },
                    new SqlParameter("@ClassroomDescription", SqlDbType.VarChar, 100)
                    {
                        Value = txtSalon.Text.Trim()
                    },
                    new SqlParameter("@UbicationId", SqlDbType.Int)
                    {
                        Value = ubicacionId
                    },
                    new SqlParameter("@Capacity", SqlDbType.Int)
                    {
                        Value = capacidad
                    },
                    new SqlParameter("@Avaliable", SqlDbType.TinyInt)
                    {
                        Value = estado
                    },
                    parametroRecursos
                        });

                MessageBox.Show(
                    "Salón y recursos guardados correctamente.",
                    "Guardado",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                Form ventana = FindForm();

                if (ventana != null)
                {
                    ventana.DialogResult = DialogResult.OK;
                    ventana.Close();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "No se pudieron guardar los cambios: " + ex.Message,
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }
    }
}
