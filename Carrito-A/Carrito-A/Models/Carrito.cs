using Carrito_A.Helpers;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;

namespace Carrito_A.Models
{
    public class Carrito
    {
        public int Id { get; set; }

        public bool Activo { get; set; } = true; // Valor por defecto para indicar que el carrito está activo

        // Relación Cliente 1 a N Carritos
        [Required(ErrorMessage = ErrMsgs.Requerido)]
        public int ClienteId { get; set; }
        public Cliente Cliente { get; set; }

        // Relación Carrito 1 a N CarritoItems
        public List<CarritoItem> CarritoItems { get; set; }  
        
        //Relación Carrito 1 a 1 Compra
        public Compra Compra { get; set; }

        [NotMapped] //no se mapea a la base de datos, es un campo calculado
        [DataType(DataType.Currency)]
        public decimal Subtotal // Calcula el subtotal del carrito sumando los subtotales de cada CarritoItem
        {
            get { return CarritoItems.Sum(ci => ci.Subtotal); }
        }
    }
}
