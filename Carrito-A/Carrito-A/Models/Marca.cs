using Carrito_A.Helpers;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Carrito_A.Models
{
    public class Marca
    {
        public int Id { get; set; }

        [Required(ErrorMessage = ErrMsgs.Requerido)]
        [StringLength(50, MinimumLength = 2, ErrorMessage = ErrMsgs.RangoString)]
        [RegularExpression(@"^[a-zA-ZáéíóúÁÉÍÓÚñÑ0-9 .&'\-]+$", ErrorMessage = ErrMsgs.FormatoProducto)]
        public string Nombre { get; set; } // No se puede repetir Marca.Nombre (índice único en MiDbContext + validación en controller)

        [Required(ErrorMessage = ErrMsgs.Requerido)]
        [StringLength(200, MinimumLength = 3, ErrorMessage = ErrMsgs.RangoString)]
        [RegularExpression(@"^[a-zA-ZáéíóúÁÉÍÓÚñÑ0-9.,;:()\- ]+$", ErrorMessage = ErrMsgs.FormatoProducto)]
        [DataType(DataType.MultilineText)]
        [Display(Name = "Descripción")]
        public string Descripcion { get; set; }
        public List<Producto> Productos { get; set; }
    }
}