using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Carrito_A.Data;
using Carrito_A.Models;
using Carrito_A.Models.ViewModels;

namespace Carrito_A.Controllers
{
    public class ComprasController : Controller
    {
        private readonly MiDbContext _context;

        public ComprasController(MiDbContext context)
        {
            _context = context;
        }

        // ==========================================
        // INDEX - COMPRAS DEL MES
        // SOLO EMPLEADOS
        // Ordenadas por valor de compra, de mayor a menor
        // ==========================================

        // GET: Compras
        [Authorize(Roles = Roles.Empleado)]
        public async Task<IActionResult> Index()
        {
            var hoy = DateTime.Now;
            var inicioDeMes = new DateTime(hoy.Year, hoy.Month, 1);
            var inicioDeMesSiguiente = inicioDeMes.AddMonths(1);

            var comprasDelMes = _context.Compras
                .Include(c => c.Cliente)
                .Where(c =>
                    c.Fecha >= inicioDeMes &&
                    c.Fecha < inicioDeMesSiguiente)
                .OrderByDescending(c => c.Total);

            return View(await comprasDelMes.ToListAsync());
        }

        // ==========================================
        // MIS COMPRAS - HISTORIAL DEL CLIENTE
        // SOLO CLIENTES
        // Código de compra, fecha, sucursal y monto
        // ==========================================

        // GET: Compras/MisCompras
        [Authorize(Roles = Roles.Cliente)]
        public async Task<IActionResult> MisCompras()
        {
            int clienteId = ObtenerIdUsuarioActual();

            var compras = await _context.Compras
                .Include(c => c.Sucursal)
                .Where(c => c.ClienteId == clienteId)
                .OrderByDescending(c => c.Fecha)
                .ToListAsync();

            return View(compras);
        }

        // ==========================================
        // DETAILS - DETALLES DE UNA COMPRA
        // EMPLEADOS (cualquiera) Y CLIENTES (solo las propias)
        // ==========================================

        // GET: Compras/Details/5
        [Authorize(Roles = Roles.Empleado + "," + Roles.Cliente)]
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var compra = await _context.Compras
                .Include(c => c.Cliente)
                .Include(c => c.Sucursal)
                .Include(c => c.Carrito)
                    .ThenInclude(ca => ca.CarritoItems)
                        .ThenInclude(ci => ci.Producto)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (compra == null)
            {
                return NotFound();
            }

            // Un cliente solo puede ver sus propias compras
            if (User.IsInRole(Roles.Cliente) &&
                compra.ClienteId != ObtenerIdUsuarioActual())
            {
                return Forbid();
            }

            return View(compra);
        }

        // ==========================================================
        // PROCESO DE COMPRA (WIZARD) - SOLO CLIENTES
        // ==========================================================

        // ------------------------------------------
        // PASO 1: resumen del carrito y elección de sucursal
        // ------------------------------------------

        // GET: Compras/Comprar
        [Authorize(Roles = Roles.Cliente)]
        public async Task<IActionResult> Comprar()
        {
            var carrito = await ObtenerCarritoActivoAsync();

            if (carrito == null || !carrito.CarritoItems.Any())
            {
                TempData["Mensaje"] =
                    "Tu carrito está vacío. Agregá productos antes de comprar.";

                return RedirectToAction("Index", "Carritos");
            }

            return View(await ArmarComprarAsync(carrito, 0));
        }

        // ------------------------------------------
        // PASO 2: validar stock y finalizar la compra
        // También lo usan los botones "Comprar en esta sucursal"
        // de las alternativas (se revalida el stock cada vez)
        // ------------------------------------------

        // POST: Compras/Comprar
        [Authorize(Roles = Roles.Cliente)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Comprar(int sucursalId)
        {
            var carrito = await ObtenerCarritoActivoAsync();

            if (carrito == null || !carrito.CarritoItems.Any())
            {
                TempData["Mensaje"] =
                    "Tu carrito está vacío. Agregá productos antes de comprar.";

                return RedirectToAction("Index", "Carritos");
            }

            // La sucursal tiene que existir y estar activa
            var sucursal = await _context.Sucursales
                .FirstOrDefaultAsync(s =>
                    s.Id == sucursalId &&
                    s.Activa);

            if (sucursal == null)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Seleccioná una sucursal válida.");

                return View(
                    await ArmarComprarAsync(carrito, sucursalId));
            }

            // Los productos pausados no se pueden comprar
            var pausados = carrito.CarritoItems
                .Where(ci => !ci.Producto.Activo)
                .Select(ci => ci.Producto.Nombre)
                .ToList();

            if (pausados.Any())
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Hay productos pausados en tu carrito: " +
                    string.Join(", ", pausados) +
                    ". Quitalos del carrito para continuar.");

                return View(
                    await ArmarComprarAsync(carrito, sucursalId));
            }

            // Verificar stock en la sucursal elegida
            var faltantes =
                await ObtenerFaltantesAsync(carrito, sucursal.Id);

            if (!faltantes.Any())
            {
                return await FinalizarCompraAsync(
                    carrito,
                    sucursal);
            }

            // No alcanza el stock:
            // se buscan otras sucursales que tengan TODO el carrito
            var alternativas = new List<Sucursal>();

            var otrasSucursales = await _context.Sucursales
                .Where(s =>
                    s.Activa &&
                    s.Id != sucursal.Id)
                .OrderBy(s => s.Nombre)
                .ToListAsync();

            foreach (var otra in otrasSucursales)
            {
                var faltantesOtra =
                    await ObtenerFaltantesAsync(
                        carrito,
                        otra.Id);

                if (!faltantesOtra.Any())
                {
                    alternativas.Add(otra);
                }
            }

            return View(
                "SinStock",
                new SinStockViewModel
                {
                    SucursalElegida = sucursal,
                    Faltantes = faltantes,
                    Alternativas = alternativas
                });
        }

        // ------------------------------------------
        // CANCELAR LA COMPRA:
        // advertencia previa y vaciado del carrito
        // ------------------------------------------

        // GET: Compras/CancelarCompra
        [Authorize(Roles = Roles.Cliente)]
        public IActionResult CancelarCompra()
        {
            return View();
        }

        // POST: Compras/CancelarCompra
        [Authorize(Roles = Roles.Cliente)]
        [HttpPost]
        [ActionName("CancelarCompra")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelarCompraConfirmada()
        {
            var carrito = await ObtenerCarritoActivoAsync();

            if (carrito != null &&
                carrito.CarritoItems.Any())
            {
                _context.CarritoItems
                    .RemoveRange(carrito.CarritoItems);

                await _context.SaveChangesAsync();
            }

            TempData["Mensaje"] =
                "La compra fue cancelada y tu carrito quedó vacío.";

            return RedirectToAction(
                "Index",
                "Carritos");
        }

        // ------------------------------------------
        // COMPROBANTE DE LA COMPRA REALIZADA
        // ------------------------------------------

        // GET: Compras/Comprobante/5
        [Authorize(Roles = Roles.Cliente)]
        public async Task<IActionResult> Comprobante(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            int clienteId = ObtenerIdUsuarioActual();

            // Solo se puede ver el comprobante
            // de una compra propia
            var compra = await _context.Compras
                .Include(c => c.Cliente)
                .Include(c => c.Sucursal)
                .Include(c => c.Carrito)
                    .ThenInclude(ca => ca.CarritoItems)
                        .ThenInclude(ci => ci.Producto)
                .FirstOrDefaultAsync(c =>
                    c.Id == id &&
                    c.ClienteId == clienteId);

            if (compra == null)
            {
                return NotFound();
            }

            return View(compra);
        }

        // ==========================================
        // LAS COMPRAS NO SE PUEDEN ELIMINAR
        // ==========================================

        // No se implementan Delete ni DeleteConfirmed
        // porque la consigna no permite eliminar compras.

        // ==========================================
        // LAS COMPRAS SE GENERAN DESDE EL PROCESO
        // DE COMPRA DEL CLIENTE
        // ==========================================

        // No se implementan Create ni Edit manuales.
        // La compra se crea automáticamente al finalizar
        // correctamente el proceso de compra.

        // ==========================================
        // AUXILIARES
        // ==========================================

        // Id (int) de la persona logueada,
        // tomado de la cookie de autenticación
        private int ObtenerIdUsuarioActual()
        {
            return int.Parse(
                User.FindFirstValue(
                    ClaimTypes.NameIdentifier));
        }

        // Carrito activo del cliente logueado,
        // con sus ítems y productos
        private async Task<Carrito> ObtenerCarritoActivoAsync()
        {
            int clienteId = ObtenerIdUsuarioActual();

            return await _context.Carritos
                .Include(c => c.CarritoItems)
                    .ThenInclude(ci => ci.Producto)
                .FirstOrDefaultAsync(c =>
                    c.ClienteId == clienteId &&
                    c.Activo);
        }

        private async Task<ComprarViewModel> ArmarComprarAsync(
            Carrito carrito,
            int sucursalId)
        {
            return new ComprarViewModel
            {
                Carrito = carrito,

                Sucursales = await _context.Sucursales
                    .Where(s => s.Activa)
                    .OrderBy(s => s.Nombre)
                    .ToListAsync(),

                SucursalId = sucursalId
            };
        }

        // Devuelve los productos del carrito
        // que NO tienen stock suficiente en la sucursal.
        // Si la lista está vacía,
        // la sucursal puede cubrir todo el carrito.
        private async Task<List<string>> ObtenerFaltantesAsync(
            Carrito carrito,
            int sucursalId)
        {
            var faltantes = new List<string>();

            foreach (var item in carrito.CarritoItems)
            {
                int disponible = await _context.StockItems
                    .Where(si =>
                        si.SucursalId == sucursalId &&
                        si.ProductoId == item.ProductoId)
                    .Select(si => si.Cantidad)
                    .FirstOrDefaultAsync();

                if (disponible < item.Cantidad)
                {
                    faltantes.Add(
                        $"{item.Producto.Nombre} " +
                        $"(pediste {item.Cantidad}, " +
                        $"disponible {disponible})");
                }
            }

            return faltantes;
        }

        // Descuenta el stock,
        // registra la compra con su total,
        // desactiva el carrito y crea uno nuevo.
        // Todo se guarda en un único SaveChanges
        // (todo o nada).
        private async Task<IActionResult> FinalizarCompraAsync(
            Carrito carrito,
            Sucursal sucursal)
        {
            foreach (var item in carrito.CarritoItems)
            {
                var stock = await _context.StockItems
                    .FirstAsync(si =>
                        si.SucursalId == sucursal.Id &&
                        si.ProductoId == item.ProductoId);

                stock.Cantidad -= item.Cantidad;
            }

            var compra = new Compra
            {
                ClienteId = carrito.ClienteId,
                CarritoId = carrito.Id,
                SucursalId = sucursal.Id,
                Fecha = DateTime.Now,

                // Total persistido
                Total = carrito.CarritoItems
                    .Sum(ci => ci.Subtotal)
            };

            _context.Compras.Add(compra);

            // El carrito de la compra pasa a inactivo
            // y se crea uno nuevo
            carrito.Activo = false;

            _context.Carritos.Add(
                new Carrito
                {
                    ClienteId = carrito.ClienteId,
                    Activo = true
                });

            await _context.SaveChangesAsync();

            return RedirectToAction(
                nameof(Comprobante),
                new { id = compra.Id });
        }
    }
}