using Carrito_A.Helpers;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Carrito_A.Models
{
    public class CarritoItem
    {
        // CarritoItem es la entidad intermedia entre Carrito y Producto (relacion N a N)
        // no tiene Id propio: su clave es compuesta por CarritoId + ProductoId
        // (se configura con HasKey en MiDbContext)
        // asi el mismo producto no puede estar dos veces en el mismo carrito

        // Relación Carrito 1 a N CarritoItems
        public int CarritoId { get; set; }
        public Carrito Carrito { get; set; }

        // Relación Producto 1 a N CarritoItems
        public int ProductoId { get; set; }
        public Producto Producto { get; set; }

        [Required(ErrorMessage = ErrMsgs.Requerido)]
        [Range(typeof(decimal), Alias.DecimalMinimo, Alias.DecimalMaximo, MinimumIsExclusive = true, ErrorMessage = ErrMsgs.RangoPrecio)]
        [DataType(DataType.Currency)]
        public decimal ValorUnitario { get; set; } //debe tomar el valor de Producto.PrecioVigente al momento de agregarse al carrito

        [Required(ErrorMessage = ErrMsgs.CarritoNoVacio)]
        [Range(0, int.MaxValue, MinimumIsExclusive = true, ErrorMessage = ErrMsgs.RangoCarrito)] // Asegura que la cantidad sea mayor a 0
        public int Cantidad { get; set; } // debe ser mayor a 0 con mensaje de error

        [NotMapped] //no se mapea a la base de datos, es un campo calculado
        [DataType(DataType.Currency)]
        public decimal Subtotal
        {
            get { return ValorUnitario * Cantidad; }
        }
    }
}