using Carrito_A.Helpers;
using System.ComponentModel.DataAnnotations;

namespace Carrito_A.Models
{
    public class Empleado : Persona
    {
        [Required(ErrorMessage = ErrMsgs.Requerido)]
        [StringLength(11, ErrorMessage = ErrMsgs.RangoLegajo)]
        // formato del legajo: EMP- y 4 numeros (de EMP-0001 a EMP-9999)
        // lo genera el sistema al dar de alta al empleado con GenerarLegajoAsync
        [RegularExpression(@"^EMP-\d{4}$", ErrorMessage = ErrMsgs.FormatoLegajo)]
        [Display(Name = "Legajo")]
        public string Legajo { get; set; }
    }
}