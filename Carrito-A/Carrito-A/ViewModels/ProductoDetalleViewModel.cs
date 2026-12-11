using System.Collections.Generic;

namespace Carrito_A.Models.ViewModels
{
    // datos que necesita la ficha del producto (Productos/Details)
    // se usa un ViewModel porque la ficha muestra mas cosas que el producto:
    // en que sucursales hay stock y otros productos parecidos
    public class ProductoDetalleViewModel
    {
        // producto que se muestra, con su categoria y su marca
        public Producto Producto { get; set; }

        // sucursales activas, para mostrar la disponibilidad en cada una
        public List<Sucursal> Sucursales { get; set; } = new List<Sucursal>();

        // Id de las sucursales que tienen stock de este producto (cantidad mayor a 0)
        // solo se usa para mostrar "Disponible" o "Sin stock", al cliente no se le muestra la cantidad
        public List<int> SucursalesConStock { get; set; } = new List<int>();

        // productos relacionados: de la misma categoria o de la misma marca
        public List<Producto> Relacionados { get; set; } = new List<Producto>();
    }
}
