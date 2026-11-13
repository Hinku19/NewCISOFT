using CISOFTDataOperations.Security;

namespace CISOFTNEW.Servicios
{
    /// <summary>
    /// Usuario que inició sesión, para que los servicios de las pantallas Blazor lo puedan usar
    /// (por ejemplo, para guardar quién eliminó un registro). Lo asigna FrmMain al abrirse.
    /// </summary>
    public static class SesionActual
    {
        public static UserSession? Usuario { get; set; }
    }
}
