using Carrito_A.Helpers;
using Microsoft.AspNetCore.Identity;
using System;
using System.ComponentModel.DataAnnotations;

namespace Carrito_A.Models
{
    public class Persona : IdentityUser<int>
    {
        //public int Id { get; set; }

        [Required(ErrorMessage = ErrMsgs.Requerido)]
        [StringLength(50, MinimumLength = 3, ErrorMessage = ErrMsgs.RangoString)]
        [Display(Name = "Usuario")]
        // Lo especializamos para mantener validaciones
        public override string UserName
        {
            get { return base.UserName; }
            set { base.UserName = value; }
        }

        [Required(ErrorMessage = ErrMsgs.Requerido)]
        [StringLength(50, MinimumLength = 2, ErrorMessage = ErrMsgs.RangoString)]
        [RegularExpression(@"[a-zA-ZÁÉÍÓÚÑáéíóúñ ]+", ErrorMessage = ErrMsgs.CaracterObligatorio)]
        public string Nombre { get; set; }

        [Required(ErrorMessage = ErrMsgs.Requerido)]
        [StringLength(50, MinimumLength = 2, ErrorMessage = ErrMsgs.RangoString)]
        [RegularExpression(@"[a-zA-ZÁÉÍÓÚÑáéíóúñ ]+", ErrorMessage = ErrMsgs.CaracterObligatorio)]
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
        [RegularExpression(@"[a-zA-ZÁÉÍÓÚÑáéíóúñ0-9 .,#-]+", ErrorMessage = ErrMsgs.CaracterObligatorio)]
        [Display(Name = "Dirección")]
        public string Direccion { get; set; }

        [Required(ErrorMessage = ErrMsgs.Requerido)]
        [DataType(DataType.Date)]
        [Display(Name = "Fecha de alta")]
        public DateTime FechaAlta { get; set; } = DateTime.Now;

        [Required(ErrorMessage = ErrMsgs.Requerido)]
        [EmailAddress(ErrorMessage = ErrMsgs.EmailNoValido)]
        [Display(Name = Alias.Email)]
        public override string Email
        {
            get { return base.Email; }
            set { base.Email = value; }
        }
    }
}