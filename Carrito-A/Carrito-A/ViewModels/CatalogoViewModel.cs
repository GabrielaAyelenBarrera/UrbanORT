using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Carrito_A.Models.ViewModels
{
    // datos que necesita el catalogo de productos (Productos/Index)
    // se usa un ViewModel porque la vista necesita mas cosas que la lista de productos:
    // las categorias con su cantidad, las marcas y los filtros que eligio el cliente
    public class CatalogoViewModel
    {
        // productos que se muestran, ya filtrados y ordenados
        public List<Producto> Productos { get; set; } = new List<Producto>();

        // categorias para los chips de arriba
        public List<Categoria> Categorias { get; set; } = new List<Categoria>();

        // cantidad de productos de cada categoria, para mostrar por ejemplo "Remeras (3)"
        // la clave es el Id de la categoria y el valor es la cantidad
        public Dictionary<int, int> CantidadPorCategoria { get; set; } = new Dictionary<int, int>();

        // opciones del selector de marcas
        // es como ViewData["MarcaId"] = new SelectList(...) de los controllers pero aca se guarda en el viewmodel
        // las marcas se leen igual de la base con el _context, lo que cambia es como viajan a la vista
        // viajan a la vista con el return View(catalogo) del controller
        public SelectList Marcas { get; set; }

        // filtros que eligio el cliente, null = sin filtro (se ven todas)
        public int? CategoriaId { get; set; }
        public int? MarcaId { get; set; }

        // orden elegido: "nombre", "precio-asc" (menor precio) o "precio-desc" (mayor precio)
        // nombre es el valor por defecto, los productos se ordenan por nombre (A-Z) a menos que el cliente elija otro
        public string Orden { get; set; } = "nombre";
    }
}
