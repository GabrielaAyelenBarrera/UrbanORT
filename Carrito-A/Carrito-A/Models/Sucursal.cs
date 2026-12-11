using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Carrito_A.Helpers;

namespace Carrito_A.Models
{
    public class Sucursal
    {
        public int Id { get; set; }

        [Required(ErrorMessage = ErrMsgs.Requerido)]
        [StringLength(50, MinimumLength = 2, ErrorMessage = ErrMsgs.RangoString)]
        [RegularExpression(
            @"^[a-zA-ZáéíóúÁÉÍÓÚñÑ ]*$",
            ErrorMessage = "El campo {0} solo puede contener letras y espacios.")]
        public string Nombre { get; set; }

        [Required(ErrorMessage = ErrMsgs.Requerido)]
        [StringLength(100, MinimumLength = 5, ErrorMessage = ErrMsgs.RangoString)]
        [RegularExpression(
            @"^[a-zA-Z0-9áéíóúÁÉÍÓÚñÑ .,-]+$",
            ErrorMessage = "El campo {0} contiene caracteres no válidos.")]
        [Display(Name = Alias.Direccion)]
        public string Direccion { get; set; }

        [Required(ErrorMessage = ErrMsgs.Requerido)]
        [StringLength(15, MinimumLength = 8, ErrorMessage = ErrMsgs.RangoString)]
        [RegularExpression(
            @"^\+?[0-9 ()-]+$",
            ErrorMessage = "El formato de {0} no es válido.")]
        [Display(Name = Alias.Telefono)]
        public string Telefono { get; set; }

        [Required(ErrorMessage = ErrMsgs.Requerido)]
        [EmailAddress(ErrorMessage = ErrMsgs.EmailNoValido)]
        [DataType(DataType.EmailAddress)]
        [Display(Name = Alias.Email)]
        public string Email { get; set; }

        // si la sucursal esta activa o deshabilitada (baja logica)
        // en pantalla la columna se llama Estado y muestra Activa o Inactiva
        [Display(Name = Alias.Estado)]
        public bool Activa { get; set; }

        public List<StockItem> StockItems { get; set; }

        public List<Compra> Compras { get; set; }
    }
}