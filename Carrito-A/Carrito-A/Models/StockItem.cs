using System.ComponentModel.DataAnnotations;
using Carrito_A.Helpers;

namespace Carrito_A.Models
{
    public class StockItem
    {

        [Required(ErrorMessage = ErrMsgs.Requerido)]
        public int SucursalId { get; set; }

        public Sucursal Sucursal { get; set; }

        [Required(ErrorMessage = ErrMsgs.Requerido)]
        public int ProductoId { get; set; }

        public Producto Producto { get; set; }

        [Required(ErrorMessage = ErrMsgs.Requerido)]
        [Range(0, int.MaxValue,
            ErrorMessage = "La cantidad no puede ser menor a 0.")]
        public int Cantidad { get; set; }
    }
}