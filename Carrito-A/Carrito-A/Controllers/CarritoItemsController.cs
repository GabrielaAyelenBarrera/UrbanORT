
using Carrito_A.Data;
using Carrito_A.Helpers;
using Carrito_A.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;

namespace Carrito_A.Controllers
{
    [Authorize(Roles = Roles.Cliente)]
    public class CarritoItemsController : Controller
    {
        private readonly MiDbContext _context;
        private readonly UserManager<Persona> _userManager;

        public CarritoItemsController(
            MiDbContext context,
            UserManager<Persona> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // ==========================================
        // OBTENER CARRITO ACTIVO DEL CLIENTE
        // ==========================================

        private async Task<Carrito?> ObtenerCarritoActivo()
        {
            var usuario = await _userManager.GetUserAsync(User);

            if (usuario == null)
            {
                return null;
            }

            return await _context.Carritos
                .FirstOrDefaultAsync(c =>
                    c.ClienteId == usuario.Id &&
                    c.Activo);
        }

        // ==========================================
        // OBTENER UN ITEM DEL CARRITO ACTIVO
        // ==========================================

        // busca el item solo dentro del carrito activo del cliente logueado
        // asi nadie puede modificar items de otro carrito cambiando el productoId
        // se incluye el producto para tener su PrecioVigente y si esta activo
        private async Task<CarritoItem?> ObtenerItemDelCarrito(int productoId)
        {
            var carrito = await ObtenerCarritoActivo();

            if (carrito == null)
            {
                return null;
            }

            return await _context.CarritoItems
                .Include(c => c.Producto)
                .FirstOrDefaultAsync(c =>
                    c.CarritoId == carrito.Id &&
                    c.ProductoId == productoId);
        }

        // ==========================================
        // GET CREATE - FORMULARIO
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> Create(
            int? productoId,
            bool agregarAutomatico = false)
        {
            if (productoId == null)
            {
                return NotFound();
            }

            var carrito = await ObtenerCarritoActivo();

            if (carrito == null)
            {
                return NotFound(
                    "No se encontró un carrito activo");
            }

            var producto = await _context.Productos
            .FirstOrDefaultAsync(p =>
                p.Id == productoId &&
                p.Activo);

            if (producto == null)
            {
                return NotFound();
            }

            // Se pasa el nombre del producto a la vista para mostrarlo en el formulario
            ViewData["ProductoNombre"] = producto.Nombre;

            // Indica si el producto debe agregarse automáticamente despues de que el visitante inicio sesion
            ViewData["AgregarAutomatico"] = agregarAutomatico;

            return View(new CarritoItem
            {
                ProductoId = producto.Id,
                Cantidad = 1
            });
        }

        // ==========================================
        // POST CREATE - AGREGAR PRODUCTO
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("ProductoId,Cantidad")] CarritoItem carritoItem)
        {
            var carrito = await ObtenerCarritoActivo();

            if (carrito == null)
            {
                return NotFound(
                    "No se encontró un carrito activo");
            }

            // El carrito lo determina Identity
            // Nunca se acepta desde el formulario
            carritoItem.CarritoId = carrito.Id;

            var producto = await _context.Productos
                .FindAsync(carritoItem.ProductoId);

            if (producto == null || !producto.Activo)
            {
                ModelState.AddModelError(
                    nameof(CarritoItem.ProductoId),
                    "El producto no existe o está deshabilitado");
            }
            else
            {
                // guardar el precio vigente del producto al momento de agregarlo al carrito
                carritoItem.ValorUnitario = producto.PrecioVigente;
            }

            if (carritoItem.Cantidad <= 0)
            {
                ModelState.AddModelError(
                    nameof(CarritoItem.Cantidad),
                    "La cantidad debe ser mayor a cero");
            }

            // Estos datos los asigna el servidor
            ModelState.Remove(nameof(CarritoItem.CarritoId));
            ModelState.Remove(nameof(CarritoItem.ValorUnitario));
            ModelState.Remove(nameof(CarritoItem.Carrito));
            ModelState.Remove(nameof(CarritoItem.Producto));

            if (ModelState.IsValid)
            {
                // Se busca si el producto ya esta en el carrito activo
                var itemExistente = await _context.CarritoItems
                    .FirstOrDefaultAsync(c =>
                        c.CarritoId == carrito.Id &&
                        c.ProductoId == carritoItem.ProductoId);

                if (itemExistente != null)
                {
                    // si ya esta, en lugar de dar error se suma la cantidad
                    // asi el cliente no tiene que volver a realizar la acción de agregar
                    itemExistente.Cantidad += carritoItem.Cantidad;

                    // como el item se modifico, el ValorUnitario toma el PrecioVigente del producto
                    // esto permite que si el producto cambio de precio, el cliente vea el nuevo precio en su carrito
                    itemExistente.ValorUnitario = carritoItem.ValorUnitario;
                }
                else
                {
                    // Si no esta, se agrega como un item nuevo
                    _context.CarritoItems.Add(carritoItem);
                }

                // try/catch por la clave primaria compuesta CarritoId + ProductoId en la base:
                // si el cliente hace doble clic rapido en "Agregar al carrito", llegan dos pedidos juntos,
                // los dos no encuentran el item y los dos intentan agregarlo como nuevo
                // la base rechaza el segundo con un error de clave duplicada
                try
                {
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateException ex) when (ErroresBd.EsClaveDuplicada(ex))
                {
                    // ErroresBd es el helper del proyecto que revisa la InnerException de SQL
                    // el producto ya quedo en el carrito con el primer pedido,
                    // asi que se avisa y se muestra el carrito en vez de la pantalla de error
                    TempData["Mensaje"] = "Ese producto ya estaba en tu carrito. Podés cambiar la cantidad con + y -";
                }

                // Volver al listado de productos del carrito
                return RedirectToAction("Index", "Carritos");
            }

            // si hay errores, se vuelve a mostrar el formulario con los datos ingresados
            // errores posibles: producto deshabilitado, cantidad <= 0
            if (producto != null)
            {
                ViewData["ProductoNombre"] = producto.Nombre;
            }

            return View(carritoItem);
        }

        // ==========================================
        // POST SUMAR: BOTON + DEL CARRITO
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Sumar(int productoId)
        {
            var carritoItem = await ObtenerItemDelCarrito(productoId);

            if (carritoItem == null)
            {
                return NotFound();
            }

            // si el producto se pauso despues de agregarlo, no se deja sumar mas
            if (!carritoItem.Producto.Activo)
            {
                TempData["Mensaje"] = "Ese producto está pausado, no se puede sumar más cantidad";

                return RedirectToAction("Index", "Carritos");
            }

            // se suma 1 a la cantidad del item del carrito
            carritoItem.Cantidad++;

            // al modificar la cantidad, el ValorUnitario toma el PrecioVigente del producto
            carritoItem.ValorUnitario = carritoItem.Producto.PrecioVigente;

            await _context.SaveChangesAsync();

            return RedirectToAction("Index", "Carritos");
        }

        // ==========================================
        // POST RESTAR: BOTON - DEL CARRITO
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Restar(int productoId)
        {
            var carritoItem = await ObtenerItemDelCarrito(productoId);

            if (carritoItem == null)
            {
                return NotFound();
            }

            // la cantidad nunca baja de 1, para sacar el producto esta el boton Quitar
            if (carritoItem.Cantidad > 1)
            {
                carritoItem.Cantidad--;

                // al modificar la cantidad, el ValorUnitario toma el PrecioVigente del producto
                carritoItem.ValorUnitario = carritoItem.Producto.PrecioVigente;

                await _context.SaveChangesAsync();
            }

            return RedirectToAction("Index", "Carritos");
        }

        // ==========================================
        // POST QUITAR: SACAR UN PRODUCTO DEL CARRITO
        // ==========================================

        // se quita el item completo del carrito,
        // no se puede restar a 0, para eso esta el boton Quitar
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Quitar(int productoId)
        {
            var carritoItem = await ObtenerItemDelCarrito(productoId);

            if (carritoItem == null)
            {
                return NotFound();
            }

            _context.CarritoItems.Remove(carritoItem);
            await _context.SaveChangesAsync();

            return RedirectToAction("Index", "Carritos");
        }

        // ==========================================
        // POST VACIAR CARRITO ACTIVO
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VaciarCarrito()
        {
            // Obtener el carrito activo del usuario autenticado
            var carrito = await ObtenerCarritoActivo();

            if (carrito == null)
            {
                return NotFound(
                    "No se encontró un carrito activo");
            }

            // Obtener unicamente los items del carrito propio con el Id del carrito activo
            var items = await _context.CarritoItems
                .Where(c => c.CarritoId == carrito.Id)
                .ToListAsync();

            // Quitar todos los productos del carrito
            _context.CarritoItems.RemoveRange(items);

            await _context.SaveChangesAsync();

            // Volver a la pantalla del carrito
            return RedirectToAction("Index", "Carritos");
        }
    }
}