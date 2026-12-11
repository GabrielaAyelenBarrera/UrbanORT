using Carrito_A.Helpers;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Carrito_A.Models
{
    public class Cliente : Persona
    {

        public List<Carrito> Carritos { get; set; }
        public List<Compra> Compras { get; set; }

        [Required(ErrorMessage = ErrMsgs.Requerido)]
        [StringLength(13, MinimumLength = 12, ErrorMessage = ErrMsgs.RangoString)]
        [RegularExpression(@"^(20|23|24|27|30|33|34)-\d{7,8}-\d$", ErrorMessage = ErrMsgs.FormatoIdUnica)]
        [Display(Name = Alias.IdUnica)]
        public string IdentificacionUnica { get; set; }
    }
}