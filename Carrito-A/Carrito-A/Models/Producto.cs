using Carrito_A.Helpers;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Carrito_A.Models
{
    public class Producto
    {
        public int Id { get; set; }

        [Display(Name = Alias.Estado)]
        public bool Activo { get; set; } = true; // Valor por defecto para indicar que el producto está activo

        [Required(ErrorMessage = ErrMsgs.Requerido)]
        [RegularExpression(@"^[a-zA-Z0-9áéíóúÁÉÍÓÚüÜñÑ .,&%+®'\-]+$", ErrorMessage = ErrMsgs.FormatoProducto)] // Permite letras, números, espacios y algunos caracteres especiales
        [StringLength(50, MinimumLength = 2, ErrorMessage = ErrMsgs.RangoString)]
        public string Nombre { get; set; }

        [Required(ErrorMessage = ErrMsgs.Requerido)]
        [RegularExpression(@"^[a-zA-Z0-9áéíóúÁÉÍÓÚüÜñÑ .,;:()¿?¡!%®'\-]+$", ErrorMessage = ErrMsgs.FormatoProducto)] // Permite letras, números, espacios y algunos caracteres especiales
        [StringLength(500, MinimumLength = 3, ErrorMessage = ErrMsgs.RangoString)]
        [DataType(DataType.MultilineText)]
        [Display(Name = Alias.Descripcion)]
        public string Descripcion { get; set; }

        [Required(ErrorMessage = ErrMsgs.Requerido)]
        [Range(typeof(decimal), Alias.DecimalMinimo, Alias.DecimalMaximo, MinimumIsExclusive = true, ErrorMessage = ErrMsgs.RangoPrecio)]
        [DataType(DataType.Currency)]
        [Display(Name = Alias.PrecioVigente)]
        public decimal PrecioVigente { get; set; }

        // Relación Categoria 1 a N Productos
        [Required(ErrorMessage = ErrMsgs.Requerido)]
        [Display(Name = Alias.Categoria)]
        public int CategoriaId { get; set; }

        [Display(Name = Alias.Categoria)]
        public Categoria Categoria { get; set; }

        // si el producto no tiene foto propia, se usa sin-imagen.png
        // que esta en la misma carpeta que las fotos de los productos
        [Required(ErrorMessage = ErrMsgs.Requerido)]
        [RegularExpression(@"^[a-zA-Z0-9_\-/\\ ]+\.[a-zA-Z0-9]+$", ErrorMessage = ErrMsgs.FormatoImagen)]
        [StringLength(255, MinimumLength = 3, ErrorMessage = ErrMsgs.RangoString)]
        public string Imagen { get; set; } = "/images/productos/sin-imagen.png";

        // Relación Marca 1 a N Productos
        [Required(ErrorMessage = ErrMsgs.Requerido)]
        [Display(Name = Alias.Marca)]
        public int MarcaId { get; set; }

        [Display(Name = Alias.Marca)]
        public Marca Marca { get; set; }
        public List<StockItem> StockItems { get; set; }
        public List<CarritoItem> CarritoItems { get; set; }
    }
}