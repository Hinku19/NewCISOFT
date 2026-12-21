
using System;
using System.Drawing;
using System.Windows.Forms;

public static class FormHelper
{
    public static void MostrarUserControl(
    UserControl pantalla,
    Form formularioPadre,
    Action<DialogResult> alCerrar = null,
    string titulo = "",
    Action<Form> configurarVentana = null)
    {
        if (pantalla == null)
            throw new ArgumentNullException(nameof(pantalla));

        Size tamanoOriginal = pantalla.Size;

        Screen monitor = formularioPadre != null
            ? Screen.FromControl(formularioPadre)
            : Screen.PrimaryScreen;

        Rectangle areaDisponible = monitor.WorkingArea;

        int margen = 40;

        int anchoMaximo = areaDisponible.Width - margen;
        int altoMaximo = areaDisponible.Height - margen;

        int anchoVentana = Math.Min(
            tamanoOriginal.Width, anchoMaximo);

        int altoVentana = Math.Min(
            tamanoOriginal.Height, altoMaximo);

        using (Form ventana = new Form())
        using (Panel contenedor = new Panel())
        {
            ventana.Text = titulo;
            ventana.FormBorderStyle = FormBorderStyle.None;
            ventana.BackColor = Color.FromArgb(19, 64, 116);
            ventana.Padding = new Padding(2);

            ventana.StartPosition = formularioPadre != null
                ? FormStartPosition.CenterParent
                : FormStartPosition.CenterScreen;

            ventana.ShowInTaskbar = false;
            ventana.ClientSize = new Size(
                anchoVentana,
                altoVentana
            );

            contenedor.Dock = DockStyle.Fill;
            contenedor.AutoScroll = true;
            contenedor.BackColor = Color.White;

            pantalla.Dock = DockStyle.None;
            pantalla.Location = Point.Empty;
            pantalla.Size = tamanoOriginal;

            contenedor.Controls.Add(pantalla);
            contenedor.AutoScrollMinSize = tamanoOriginal;

            ventana.Controls.Add(contenedor);

            configurarVentana?.Invoke(ventana);

            ventana.FormClosed += (s, e) =>
            {
                alCerrar?.Invoke(ventana.DialogResult);
            };

            ventana.ShowDialog(formularioPadre);
        }
    }
}

