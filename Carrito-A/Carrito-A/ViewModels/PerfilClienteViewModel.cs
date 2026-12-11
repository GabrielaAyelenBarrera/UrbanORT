using Carrito_A.Helpers;
using System.ComponentModel.DataAnnotations;

namespace Carrito_A.Models.ViewModels
{
    public class PerfilClienteViewModel
    {
        // =====================================
        // DATOS DE SOLO LECTURA (no se pueden modificar)
        // =====================================

        public string Nombre { get; set; }

        public string Apellido { get; set; }

        public string DNI { get; set; }

        [Display(Name = Alias.Email)]
        public string Email { get; set; }

        [Display(Name = Alias.IdUnica)]
        public string IdentificacionUnica { get; set; }

        // =====================================
        // DATOS DE CONTACTO (editables por el cliente)
        // =====================================

        [Required(ErrorMessage = ErrMsgs.Requerido)]
        [StringLength(15, MinimumLength = 8, ErrorMessage = ErrMsgs.RangoString)]
        [RegularExpression(@"^\d+$", ErrorMessage = ErrMsgs.SoloNumeros)]
        [Display(Name = "Teléfono")]
        public string Telefono { get; set; }

        [Required(ErrorMessage = ErrMsgs.Requerido)]
        [StringLength(150, MinimumLength = 5, ErrorMessage = ErrMsgs.RangoString)]
        [RegularExpression(@"[a-zA-ZÁÉÍÓÚÑáéíóúñ0-9 .,#-]+", ErrorMessage = ErrMsgs.CaracterObligatorio)]
        [Display(Name = "Dirección")]
        public string Direccion { get; set; }
    }
}