using Carrito_A.Data;
using Carrito_A.Models;

// Permite utilizar la clase Roles.
using Carrito_A.Helpers;

// Permite restringir acciones según el rol del usuario.
using Microsoft.AspNetCore.Authorization;

// Permite utilizar Controller, IActionResult y las vistas.
using Microsoft.AspNetCore.Mvc;

// Permite generar listas desplegables.
using Microsoft.AspNetCore.Mvc.Rendering;

// Permite utilizar Include, AnyAsync, ToListAsync, etc.
using Microsoft.EntityFrameworkCore;

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;


// Controlador encargado de gestionar el stock
// de los productos en las distintas sucursales.
public class StockItemsController : Controller
{
    // Permite acceder a la base de datos.
    private readonly MiDbContext _context;

    // Constructor: recibe MiDbContext automáticamente
    // mediante la inyección de dependencias.
    public StockItemsController(MiDbContext context)
    {
        _context = context;
    }


    // ============================================
    // GET: STOCKITEMS
    // SOLO EMPLEADO
    // ============================================

    // el stock es un dato de gestion, por eso solo lo ve el empleado
    // el cliente ve la disponibilidad por sucursal en la ficha del producto
    [Authorize(Roles = Roles.Empleado)]
    public async Task<IActionResult> Index(int? sucursalId)
    {
        // Obtiene los registros de stock e incluye
        // los datos relacionados de Sucursal y Producto.
        var stockItems = _context.StockItems
            .Include(s => s.Sucursal)
            .Include(s => s.Producto)
            .AsQueryable();

        // Si se recibió un Id de sucursal,
        // el listado se filtra por esa sucursal.
        if (sucursalId.HasValue)
        {
            // Comprueba que la sucursal exista.
            bool existeSucursal = await _context.Sucursales
                .AnyAsync(s => s.Id == sucursalId.Value);

            // Si no existe, devuelve error 404.
            if (!existeSucursal)
            {
                return NotFound();
            }

            // Muestra solamente el stock
            // de la sucursal seleccionada.
            stockItems = stockItems.Where(s =>
                s.SucursalId == sucursalId.Value);
        }

        // Guarda el filtro seleccionado para la View.
        ViewData["SucursalSeleccionada"] = sucursalId;

        // Ordena por sucursal y luego por producto.
        // Ejecuta la consulta y envía los datos a Index.cshtml.
        return View(await stockItems
            .OrderBy(s => s.Sucursal.Nombre)
            .ThenBy(s => s.Producto.Nombre)
            .ToListAsync());
    }


    // ============================================
    // GET: STOCKITEMS/Details
    // SOLO EMPLEADO
    // se busca por la clave compuesta: SucursalId + ProductoId
    // ============================================

    [Authorize(Roles = Roles.Empleado)]
    [HttpGet]
    public async Task<IActionResult> Details(
        int sucursalId,
        int productoId)
    {
        var stockitem = await _context.StockItems
            .Include(s => s.Sucursal)
            .Include(s => s.Producto)
            .FirstOrDefaultAsync(s =>
                s.SucursalId == sucursalId &&
                s.ProductoId == productoId);

        if (stockitem == null)
        {
            return NotFound();
        }

        return View(stockitem);
    }



    // ============================================
    // CARGAR OPCIONES DEL FORMULARIO CREATE
    // ============================================

    // Prepara las sucursales y productos que se podrán
    // seleccionar al crear un nuevo registro de stock.
    private async Task CargarOpcionesCreate(
        int? sucursalId,
        int? productoId = null)
    {
        // Considera solamente productos activos.
        var productosActivos = _context.Productos
            .Where(p => p.Activo);

        // Busca sucursales activas que todavía tengan
        // algún producto disponible para registrar.
        var sucursalesDisponibles = await _context.Sucursales
            .Where(s => s.Activa &&
                productosActivos.Any(p =>
                    !_context.StockItems.Any(si =>
                        si.SucursalId == s.Id &&
                        si.ProductoId == p.Id)))
            .OrderBy(s => s.Nombre)
            .ToListAsync();

        // Inicialmente prepara una lista vacía de productos.
        var productosDisponibles = new List<Producto>();

        // Si ya se eligió una sucursal,
        // busca los productos que todavía no tiene.
        if (sucursalId.HasValue)
        {
            productosDisponibles = await productosActivos
                .Where(p => !_context.StockItems.Any(si =>
                    si.SucursalId == sucursalId.Value &&
                    si.ProductoId == p.Id))
                .OrderBy(p => p.Nombre)
                .ToListAsync();
        }

        // Prepara el desplegable de sucursales.
        ViewData["SucursalId"] = new SelectList(
            sucursalesDisponibles,
            "Id",
            "Nombre",
            sucursalId
        );

        // Prepara el desplegable de productos.
        ViewData["ProductoId"] = new SelectList(
            productosDisponibles,
            "Id",
            "Nombre",
            productoId
        );
        // Recupera el nombre de la sucursal seleccionada.
        // La View lo mostrará sin permitir cambiarla.
        ViewData["NombreSucursal"] = sucursalId.HasValue
            ? await _context.Sucursales
                .Where(s => s.Id == sucursalId.Value)
                .Select(s => s.Nombre)
                .FirstOrDefaultAsync()
            : null;
        // Recuerda qué sucursal se seleccionó.
        ViewData["SucursalSeleccionada"] = sucursalId;

        // Indica si no quedan sucursales disponibles
        // para registrar productos nuevos.
        ViewData["SinSucursalesDisponibles"] =
            sucursalesDisponibles.Count == 0;
    }



    // ============================================
    // GET: STOCKITEMS/Create
    // SOLO EMPLEADO
    // ============================================

    // Solo los empleados pueden crear registros de stock.
    [Authorize(Roles = Roles.Empleado)]
    [HttpGet]
    public async Task<IActionResult> Create(int? sucursalId)
    {
        // Si no se recibió una sucursal,
        // vuelve al listado para que el empleado elija una.
        if (!sucursalId.HasValue)
        {
            return RedirectToAction(
                "Index",
                "Sucursales"
            );
        }

        // Verifica que la sucursal exista y esté activa.
        bool sucursalValida = await _context.Sucursales
            .AnyAsync(s =>
                s.Id == sucursalId.Value &&
                s.Activa);

        // No permite crear stock en sucursales
        // inexistentes o desactivadas.
        if (!sucursalValida)
        {
            return NotFound();
        }

        // Carga los productos activos que todavía
        // no están registrados en esa sucursal.
        await CargarOpcionesCreate(sucursalId);

        // Abre Create.cshtml con la sucursal ya definida.
        return View();
    }



    // ============================================
    // POST: STOCKITEMS/Create
    // SOLO EMPLEADO
    // ============================================

    // Recibe los datos enviados desde Create.cshtml.
    [Authorize(Roles = Roles.Empleado)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("SucursalId,ProductoId,Cantidad")] StockItem stockitem)
    {
        // Comprueba que la sucursal exista y esté activa.
        bool sucursalActiva = await _context.Sucursales
            .AnyAsync(s =>
                s.Id == stockitem.SucursalId &&
                s.Activa);

        // Si no está activa, agrega un error de validación.
        if (!sucursalActiva)
        {
            ModelState.AddModelError(
                nameof(StockItem.SucursalId),
                "Debe seleccionar una sucursal activa."
            );
        }

        // Comprueba que el producto exista y esté activo.
        bool productoActivo = await _context.Productos
            .AnyAsync(p =>
                p.Id == stockitem.ProductoId &&
                p.Activo);

        // Si no está activo, agrega un error.
        if (!productoActivo)
        {
            ModelState.AddModelError(
                nameof(StockItem.ProductoId),
                "Debe seleccionar un producto activo."
            );
        }

        // Comprueba si el producto ya está registrado
        // en la sucursal seleccionada.
        bool stockExistente = await _context.StockItems
            .AnyAsync(s =>
                s.SucursalId == stockitem.SucursalId &&
                s.ProductoId == stockitem.ProductoId);

        // Evita duplicar el mismo producto en una sucursal.
        if (stockExistente)
        {
            ModelState.AddModelError(
                nameof(StockItem.ProductoId),
                "Este producto ya está registrado en la sucursal."
            );
        }

        // No permite crear cantidades negativas.
        if (stockitem.Cantidad < 0)
        {
            ModelState.AddModelError(
                nameof(StockItem.Cantidad),
                "La cantidad no puede ser negativa."
            );
        }

        // Las propiedades navegacionales no se reciben
        // desde el formulario; las relaciones se indican
        // mediante SucursalId y ProductoId.
        ModelState.Remove(nameof(StockItem.Sucursal));
        ModelState.Remove(nameof(StockItem.Producto));

        // Si todos los datos son válidos, guarda el stock.
        // si hubo algun error de validacion no se guarda nada
        // y mas abajo se vuelve al formulario mostrando los errores
        if (ModelState.IsValid)
        {
            _context.StockItems.Add(stockitem);

            // try/catch por la clave compuesta SucursalId + ProductoId:
            // el AnyAsync de arriba controla antes de guardar, pero si dos empleados
            // cargan el mismo producto en la misma sucursal al mismo tiempo,
            // los dos pasan ese control y la base rechaza el segundo con clave duplicada
            try
            {
                // Intenta guardar el nuevo registro de stock.
                await _context.SaveChangesAsync();

                // Si se guardó correctamente, vuelve al listado.
                return RedirectToAction(
                    nameof(Index),
                    new { sucursalId = stockitem.SucursalId }
                );
            }
            catch (DbUpdateException ex) when (ErroresBd.EsClaveDuplicada(ex))
            {
                // ErroresBd es el helper del proyecto que revisa la InnerException de SQL
                // Evita dejar el registro pendiente de inserción.
                _context.Entry(stockitem).State = EntityState.Detached;

                ModelState.AddModelError(
                    nameof(StockItem.ProductoId),
                    "Este producto ya está registrado en la sucursal."
                );
            }
        }


        // Si hubo errores, vuelve a cargar
        // las opciones del formulario.
        await CargarOpcionesCreate(
            stockitem.SucursalId,
            stockitem.ProductoId
        );

        // Muestra nuevamente el formulario con los errores.
        return View(stockitem);
    }


    // ============================================
    // GET: STOCKITEMS/Edit/5
    // SOLO EMPLEADO
    // ============================================


    // Abre el formulario de edición tradicional.
    [Authorize(Roles = Roles.Empleado)]
    [HttpGet]
    public async Task<IActionResult> Edit(
        int sucursalId,
        int productoId)
    {
        // Busca el stock usando las dos claves.
        var stockitem = await _context.StockItems
            .Include(s => s.Sucursal)
            .Include(s => s.Producto)
            .FirstOrDefaultAsync(s =>
                s.SucursalId == sucursalId &&
                s.ProductoId == productoId);

        // Si no existe, devuelve 404.
        if (stockitem == null)
        {
            return NotFound();
        }

        // Muestra Edit.cshtml.
        return View(stockitem);
    }


    // ============================================
    // POST: STOCKITEMS/Edit/5
    // SOLO EMPLEADO
    // ============================================

    // Recibe las modificaciones desde Edit.cshtml.
    [Authorize(Roles = Roles.Empleado)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int sucursalId,
        int productoId,
        int? cantidad)
    {
        // Busca el registro usando la clave compuesta.
        var stockitemExistente = await _context.StockItems
            .Include(s => s.Sucursal)
            .Include(s => s.Producto)
            .FirstOrDefaultAsync(s =>
                s.SucursalId == sucursalId &&
                s.ProductoId == productoId);

        // Si no existe, devuelve 404.
        if (stockitemExistente == null)
        {
            return NotFound();
        }

        // Valida la cantidad ingresada.
        if (!cantidad.HasValue || cantidad.Value < 0)
        {
            ModelState.AddModelError(
                nameof(StockItem.Cantidad),
                "La cantidad no puede estar vacía ni ser negativa."
            );
        }

        // Si hay errores, vuelve al formulario.
        if (!ModelState.IsValid)
        {
            return View(stockitemExistente);
        }

        // Modifica solamente la cantidad.
        stockitemExistente.Cantidad = cantidad.Value;

        try
        {
            // Intenta guardar la nueva cantidad.
            await _context.SaveChangesAsync();

            // Si se guardó correctamente, vuelve al listado.
            return RedirectToAction(
                nameof(Index),
                new { sucursalId }
            );
        }
        catch (DbUpdateConcurrencyException)
        {
            // Comprueba si el registro todavía existe.
            bool existe = await _context.StockItems
                .AnyAsync(s =>
                    s.SucursalId == sucursalId &&
                    s.ProductoId == productoId);

            if (!existe)
            {
                return NotFound();
            }

            ModelState.AddModelError(
                "",
                "No se pudo guardar porque el stock fue modificado por otro proceso."
            );
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(
                "",
                "Ocurrió un error al guardar la cantidad de stock."
            );
        }

        // Si ocurrió un error, vuelve al formulario.
        return View(stockitemExistente);
    }



    // ============================================
    // POST: ACTUALIZAR CANTIDAD DESDE INDEX
    // SOLO EMPLEADO
    // ============================================

    // Permite actualizar stock desde Index.cshtml.
    [Authorize(Roles = Roles.Empleado)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ActualizarCantidad(
        int sucursalId,
        int productoId,
        int? cantidad)
    {
        // Busca el stock usando la clave compuesta.
        var stockitem = await _context.StockItems
            .FirstOrDefaultAsync(s =>
                s.SucursalId == sucursalId &&
                s.ProductoId == productoId);

        // Si no existe, devuelve 404.
        if (stockitem == null)
        {
            return NotFound();
        }

        // Valida que la cantidad no sea nula ni negativa.
        if (!cantidad.HasValue || cantidad.Value < 0)
        {
            TempData["StockError"] =
                "Ingresá una cantidad válida, mayor o igual a 0.";

            return RedirectToAction(
                nameof(Index),
                new { sucursalId = stockitem.SucursalId }
            );
        }

        // Actualiza solamente la cantidad.
        stockitem.Cantidad = cantidad.Value;

        try
        {
            // Intenta guardar el cambio en la base de datos.
            await _context.SaveChangesAsync();

            TempData["StockExito"] =
                "La cantidad de stock se actualizó correctamente.";
        }
        catch (DbUpdateException)
        {
            // Muestra un mensaje si ocurre un error al guardar.
            TempData["StockError"] =
                "No se pudo actualizar la cantidad de stock. Intentá nuevamente.";

            return RedirectToAction(
                nameof(Index),
                new { sucursalId = stockitem.SucursalId }
            );
        }

        // Si se guardó correctamente, vuelve al listado.
        return RedirectToAction(
            nameof(Index),
            new { sucursalId = stockitem.SucursalId }
        );
    }




    // ============================================
    // VERIFICAR EXISTENCIA
    // ============================================

    // Comprueba si existe un StockItem
    // identificado por SucursalId y ProductoId.
    private bool StockItemExists(int sucursalId, int productoId)
    {
        return _context.StockItems.Any(s =>
            s.SucursalId == sucursalId &&
            s.ProductoId == productoId);
    }

}