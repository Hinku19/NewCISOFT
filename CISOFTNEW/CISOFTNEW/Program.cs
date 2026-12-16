namespace CISOFTNEW
{
    internal static class Program
    {
        /// <summary>
        ///  The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            // To customize application configuration such as set high DPI settings or default font,
            // see https://aka.ms/applicationconfiguration.
            ApplicationConfiguration.Initialize();

            // A los 15 días del inicio del periodo, los que no se inscribieron salen de su grupo.
            // En segundo plano para no retrasar el inicio; si falla (sin red, SP sin actualizar)
            // se vuelve a intentar la próxima vez que se abra la app.
            Task.Run(() =>
            {
                try
                {
                    Servicios.ServicioPeriodosEscolares.SacarNoInscritos();
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine("Revisión de no inscritos: " + ex.Message);
                }
            });

            Application.Run(new FrmLogin());
        }
    }
}
