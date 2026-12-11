using Carrito_A.Helpers;
using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace Carrito_A.Models.ViewModels
{
    // datos del formulario de Create y Edit de productos (solo empleado)
    // se usa un ViewModel porque el formulario tiene un dato que el producto no tiene:
    // el archivo de la imagen que sube el empleado (IFormFile)
    // en la base se guarda solo la ruta de la imagen (Producto.Imagen), no el archivo
    public class ProductoViewModel
    {
        // 0 en Create, en Edit es el Id del producto que se esta editando
        public int Id { get; set; }

        // mismas validaciones que en Producto, para que el formulario avise igual que antes
        [Required(ErrorMessage = ErrMsgs.Requerido)]
        [RegularExpression(@"^[a-zA-Z0-9áéíóúÁÉÍÓÚüÜñÑ .,&%+®'\-]+$", ErrorMessage = ErrMsgs.FormatoProducto)]
        [StringLength(50, MinimumLength = 2, ErrorMessage = ErrMsgs.RangoString)]
        public string Nombre { get; set; }

        [Required(ErrorMessage = ErrMsgs.Requerido)]
        [RegularExpression(@"^[a-zA-Z0-9áéíóúÁÉÍÓÚüÜñÑ .,;:()¿?¡!%®'\-]+$", ErrorMessage = ErrMsgs.FormatoProducto)]
        [StringLength(500, MinimumLength = 3, ErrorMessage = ErrMsgs.RangoString)]
        [DataType(DataType.MultilineText)]
        [Display(Name = Alias.Descripcion)]
        public string Descripcion { get; set; }

        [Required(ErrorMessage = ErrMsgs.Requerido)]
        [Range(typeof(decimal), Alias.DecimalMinimo, Alias.DecimalMaximo, MinimumIsExclusive = true, ErrorMessage = ErrMsgs.RangoPrecio)]
        [DataType(DataType.Currency)]
        [Display(Name = Alias.PrecioVigente)]
        public decimal PrecioVigente { get; set; }

        [Required(ErrorMessage = ErrMsgs.Requerido)]
        [Display(Name = Alias.Categoria)]
        public int CategoriaId { get; set; }

        [Required(ErrorMessage = ErrMsgs.Requerido)]
        [Display(Name = Alias.Marca)]
        public int MarcaId { get; set; }

        // archivo que elige el empleado con "Examinar" del formulario
        // no es obligatorio: en Create si no se sube queda la imagen por defecto,
        // y en Edit si no se sube queda la imagen que ya tenia
        [Display(Name = "Imagen")]
        public IFormFile ImagenArchivo { get; set; }

        // ruta de la imagen que ya tiene el producto (solo en Edit)
        // sirve para mostrarle al empleado la foto actual antes de cambiarla
        public string ImagenActual { get; set; }
    }
}
