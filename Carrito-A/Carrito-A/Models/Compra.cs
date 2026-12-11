using Carrito_A.Helpers;
using System;
using System.ComponentModel.DataAnnotations;

namespace Carrito_A.Models
{
    public class Compra
    {
        public int Id { get; set; }

        [Range(0, int.MaxValue, MinimumIsExclusive = true, ErrorMessage = ErrMsgs.Requerido)]
        public int ClienteId { get; set; }
        public Cliente Cliente { get; set; }

        [Range(0, int.MaxValue, MinimumIsExclusive = true, ErrorMessage = ErrMsgs.Requerido)]
        public int CarritoId { get; set; }
        public Carrito Carrito { get; set; }

        [Range(0, int.MaxValue, MinimumIsExclusive = true, ErrorMessage = ErrMsgs.Requerido)]
        public int SucursalId { get; set; }
        public Sucursal Sucursal { get; set; }

        [Required(ErrorMessage = ErrMsgs.Requerido)]
        [DataType(DataType.DateTime)]
        public DateTime Fecha { get; set; }

        [Required(ErrorMessage = ErrMsgs.Requerido)]
        [Range(0.0, double.MaxValue, MinimumIsExclusive = true, ErrorMessage = ErrMsgs.RangoPrecio)]
        public decimal Total { get; set; } // Persistido, no calculado
    }
}