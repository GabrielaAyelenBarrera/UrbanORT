using Carrito_A.Helpers;
using System.ComponentModel.DataAnnotations;

namespace Carrito_A.Models.ViewModels
{
    // Datos que el empleado puede modificar de un cliente.
    // Usuario, correo y DNI se muestran pero NO se pueden cambiar:
    // modificarlos cambiaría las credenciales del cliente sin su aviso.
    public class EditarClienteViewModel
    {
        public int Id { get; set; }

        // ===== Solo lectura (se cargan desde la base) =====

        [Display(Name = "Usuario")]
        public string UserName { get; set; }

        [Display(Name = Alias.Email)]
        public string Email { get; set; }

        [Display(Name = "DNI")]
        public string DNI { get; set; }

        // ===== Editables =====

        [Required(ErrorMessage = ErrMsgs.Requerido)]
        [StringLength(50, MinimumLength = 2, ErrorMessage = ErrMsgs.RangoString)]
        [RegularExpression(@"[a-zA-ZÁÉÍÓÚÑáéíóúñ ]+", ErrorMessage = ErrMsgs.CaracterObligatorio)]
        public string Nombre { get; set; }

        [Required(ErrorMessage = ErrMsgs.Requerido)]
        [StringLength(50, MinimumLength = 2, ErrorMessage = ErrMsgs.RangoString)]
        [RegularExpression(@"[a-zA-ZÁÉÍÓÚÑáéíóúñ ]+", ErrorMessage = ErrMsgs.CaracterObligatorio)]
        public string Apellido { get; set; }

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

        [Required(ErrorMessage = ErrMsgs.Requerido)]
        [StringLength(13, MinimumLength = 12, ErrorMessage = ErrMsgs.RangoString)]
        [RegularExpression(@"^(20|23|24|27|30|33|34)-\d{7,8}-\d$", ErrorMessage = ErrMsgs.FormatoIdUnica)]
        [Display(Name = Alias.IdUnica)]
        public string IdentificacionUnica { get; set; }
    }
}