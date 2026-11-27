using CISOFTDataOperations.Security; //el compilador utiliza todo lo Security

namespace CISOFTNEW.Servicios // El nombre completo de la clase es CISOFTNEW.Servicios.SesionActual pero el
                            //namespace es el apellido para no tener que escribir todo el nombre de la clase
{
    /// <summary>
    /// Usuario que inició sesión, para que los servicios de las pantallas Blazor lo puedan usar
    /// (por ejemplo, para guardar quién eliminó un registro). Lo asigna FrmMain al abrirse.
    /// </summary>
    public static class SesionActual
    {
        public static UserSession? Usuario { get; set; } //el signo de interrogación signfica: "Este valor puede ser null"
                                                        //O sea, no tener nada. se activa con <Nullable>enable</Nullable>
                                                        //Con esta opción, el compilador te advierte cuando se usa algo que podría ser nulo, por seguridad, hay que aplicarlo
    }
}
