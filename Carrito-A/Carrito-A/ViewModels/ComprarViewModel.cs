using System.Collections.Generic;

namespace Carrito_A.Models.ViewModels
{
    // Primera pantalla del wizard: resumen del carrito + elección de sucursal
    public class ComprarViewModel
    {
        public Carrito Carrito { get; set; }

        public List<Sucursal> Sucursales { get; set; } = new List<Sucursal>();

        public int SucursalId { get; set; }
    }

    // Pantalla que se muestra cuando la sucursal elegida no tiene stock suficiente
    public class SinStockViewModel
    {
        public Sucursal SucursalElegida { get; set; }

        // Ej.: "Remera Nike (pediste 3, disponible 1)"
        public List<string> Faltantes { get; set; } = new List<string>();

        // Otras sucursales que tienen stock de TODO el carrito
        public List<Sucursal> Alternativas { get; set; } = new List<Sucursal>();
    }
}