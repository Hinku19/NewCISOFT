using System.ComponentModel.DataAnnotations;

namespace CISOFTNEW.Servicios
{
    public class Nivel
    {
        public int Id {get; set;}
        [Required(ErrorMessage = "Escribe el nombre del nivel.")]
        [StringLength(40, ErrorMessage ="Máximo 40 caracteres.")]
        public string? Nombre {get; set;}

        [StringLength(250, ErrorMessage = "Máximo 250 caracteres")]
        public string? Descripcion {get;set;}

        public bool Activo {get;set;} = true;

        public Nivel Clonar()=> (Nivel)MemberwiseClone(); 


    }
}