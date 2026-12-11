using Carrito_A.Helpers;
using System.ComponentModel.DataAnnotations;

namespace Carrito_A.Models.ViewModels
{
    // ViewModel del formulario de auto-registración de clientes.
    // Solo tiene los datos que se le piden al usuario al registrarse.
    public class RegistroViewModel
    {
        [Required(ErrorMessage = ErrMsgs.Requerido)]
        [StringLength(50, MinimumLength = 2, ErrorMessage = ErrMsgs.RangoString)]
        [Display(Name = "Nombre")]
        public string Nombre { get; set; }

        [Required(ErrorMessage = ErrMsgs.Requerido)]
        [StringLength(50, MinimumLength = 2, ErrorMessage = ErrMsgs.RangoString)]
        [Display(Name = "Apellido")]
        public string Apellido { get; set; }

        [Required(ErrorMessage = ErrMsgs.Requerido)]
        [StringLength(8, MinimumLength = 7, ErrorMessage = ErrMsgs.RangoDNI)]
        [RegularExpression(@"^\d+$", ErrorMessage = ErrMsgs.SoloNumeros)]
        [Display(Name = "DNI")]
        public string DNI { get; set; }

        [Required(ErrorMessage = ErrMsgs.Requerido)]
        [StringLength(15, MinimumLength = 8, ErrorMessage = ErrMsgs.RangoString)]
        [RegularExpression(@"^\d+$", ErrorMessage = ErrMsgs.SoloNumeros)]
        [Display(Name = "Teléfono")]
        public string Telefono { get; set; }

        [Required(ErrorMessage = ErrMsgs.Requerido)]
        [StringLength(150, MinimumLength = 5, ErrorMessage = ErrMsgs.RangoString)]
        [Display(Name = "Dirección")]
        public string Direccion { get; set; }

        [Required(ErrorMessage = ErrMsgs.Requerido)]
        [StringLength(13, MinimumLength = 12, ErrorMessage = ErrMsgs.RangoString)]
        [RegularExpression(@"^(20|23|24|27|30|33|34)-\d{7,8}-\d$", ErrorMessage = ErrMsgs.FormatoIdUnica)]
        [Display(Name = Alias.IdUnica)]
        public string IdentificacionUnica { get; set; }

        [Required(ErrorMessage = ErrMsgs.Requerido)]
        [EmailAddress(ErrorMessage = ErrMsgs.EmailNoValido)]
        [Display(Name = Alias.Email)]
        public string Email { get; set; }

        [Required(ErrorMessage = ErrMsgs.Requerido)]
        [DataType(DataType.Password)]
        [Display(Name = Alias.Password)]
        public string Password { get; set; }

        [Required(ErrorMessage = ErrMsgs.Requerido)]
        [DataType(DataType.Password)]
        [Display(Name = Alias.ConfirmPassword)]
        [Compare("Password", ErrorMessage = ErrMsgs.PasswordNoCoincide)]
        public string ConfirmPassword { get; set; }
    }
}
