using Carrito_A.Helpers;
using System.ComponentModel.DataAnnotations;

namespace Carrito_A.Models.ViewModels
{
    public class LoginViewModel
    {
        [Required(ErrorMessage = ErrMsgs.Requerido)]
        [EmailAddress(ErrorMessage = ErrMsgs.EmailNoValido)]
        public string Email { get; set; }

        [Required(ErrorMessage = ErrMsgs.Requerido)]
        [DataType(DataType.Password)]
        [Display(Name = Alias.Password)]
        public string Password { get; set; }
    }
}