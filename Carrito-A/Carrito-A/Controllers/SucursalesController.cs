using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

// Permite controlar quién puede acceder
// a las acciones del Controller.
using Microsoft.AspNetCore.Authorization;

using Carrito_A.Models;
using Carrito_A.Data;

// Permite utilizar la clase Roles.
using Carrito_A.Helpers;

using System.Threading.Tasks;
using System.Linq;


// Gestiona las operaciones relacionadas con Sucursal.
public class SucursalesController : Controller
{
    // Permite acceder a la base de datos.
    private readonly MiDbContext _context;

    // Constructor: recibe MiDbContext mediante
    // la inyección de dependencias.
    public SucursalesController(MiDbContext context)
    {
        _context = context;
    }


    // ============================================
    // GET: SUCURSALES
    // ACCESO PÚBLICO
    // ============================================

    // Permite consultar el listado de sucursales
    // sin necesidad de iniciar sesión.
    [AllowAnonymous]
    public async Task<IActionResult> Index()
    {
        // Prepara la consulta de sucursales.
        var sucursales = _context.Sucursales.AsQueryable();

        // Si el usuario no es empleado,
        // solamente puede consultar sucursales activas.
        //
        // Los empleados pueden ver todas para poder
        // administrar y reactivar las inactivas.
        if (!User.IsInRole(Roles.Empleado))
        {
            sucursales = sucursales.Where(s => s.Activa);
        }

        // Ordena las sucursales por nombre y
        // envía los resultados a Index.cshtml.
        return View(await sucursales
            .OrderBy(s => s.Nombre)
            .ToListAsync());
    }


    // ============================================
    // GET: SUCURSALES/Details/5
    // ACCESO PÚBLICO
    // ============================================

    // Permite consultar los datos de contacto
    // de una sucursal sin iniciar sesión.
    [AllowAnonymous]
    public async Task<IActionResult> Details(int? id)
    {
        // Verifica que se haya recibido un identificador.
        if (id == null)
        {
            return NotFound();
        }

        // Busca la sucursal correspondiente.
        var sucursal = await _context.Sucursales
            .FirstOrDefaultAsync(s => s.Id == id);

        // Si la sucursal no existe, devuelve 404.
        if (sucursal == null)
        {
            return NotFound();
        }

        // Los clientes y visitantes no pueden consultar
        // directamente los detalles de sucursales inactivas.
        //
        // Los empleados sí pueden consultarlas
        // porque necesitan administrarlas.
        if (!sucursal.Activa &&
            !User.IsInRole(Roles.Empleado))
        {
            return NotFound();
        }

        // Muestra sus datos en Details.cshtml.
        return View(sucursal);
    }


    // ============================================
    // GET: SUCURSALES/Create
    // SOLO EMPLEADO
    // ============================================

    // Únicamente los empleados pueden acceder
    // al formulario de creación.
    [Authorize(Roles = Roles.Empleado)]
    public IActionResult Create()
    {
        return View();
    }


    // ============================================
    // POST: SUCURSALES/Create
    // SOLO EMPLEADO
    // ============================================


    [Authorize(Roles = Roles.Empleado)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("Id,Nombre,Direccion,Telefono,Email")] Sucursal sucursal)
    {
        // Comprueba que no exista otra sucursal
        // registrada con el mismo nombre.
        bool nombreRepetido = await _context.Sucursales
            .AnyAsync(s => s.Nombre == sucursal.Nombre);

        if (nombreRepetido)
        {
            ModelState.AddModelError(
                nameof(Sucursal.Nombre),
                "Ya existe una sucursal con ese nombre."
            );
        }

        // Si los datos son válidos, intenta guardar.
        if (ModelState.IsValid)
        {
            // Toda sucursal nueva comienza activa.
            sucursal.Activa = true;

            _context.Add(sucursal);

            // try/catch por el indice unico de Nombre en la base:
            // el AnyAsync de arriba controla antes de guardar, pero si dos empleados
            // cargan el mismo nombre al mismo tiempo, los dos pasan ese control
            // y la base rechaza el segundo con un error de clave duplicada
            try
            {
                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateException ex) when (ErroresBd.EsClaveDuplicada(ex))
            {
                // ErroresBd es el helper del proyecto que revisa la InnerException de SQL
                // Evita mantener pendiente la inserción.
                _context.Entry(sucursal).State = EntityState.Detached;

                ModelState.AddModelError(
                    nameof(Sucursal.Nombre),
                    "Ya existe una sucursal con ese nombre."
                );
            }
        }

        // Si hubo errores de validación o al guardar,
        // vuelve a mostrar Create.cshtml.
        return View(sucursal);
    }



    // ============================================
    // GET: SUCURSALES/Edit/5
    // SOLO EMPLEADO
    // ============================================

    // Solamente los empleados pueden editar sucursales.
    [Authorize(Roles = Roles.Empleado)]
    public async Task<IActionResult> Edit(int? id)
    {
        // Comprueba que se haya recibido un Id.
        if (id == null)
        {
            return NotFound();
        }

        // Busca la sucursal por su identificador.
        var sucursal = await _context.Sucursales.FindAsync(id);

        // Si no existe, devuelve 404.
        if (sucursal == null)
        {
            return NotFound();
        }

        // Abre el formulario Edit.cshtml.
        return View(sucursal);
    }



    // ============================================
    // POST: SUCURSALES/Edit/5
    // SOLO EMPLEADO
    // ============================================

    // Recibe los datos modificados desde Edit.cshtml.
    [Authorize(Roles = Roles.Empleado)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int? id,
        [Bind("Id,Nombre,Direccion,Telefono,Email")] Sucursal sucursal)
    {
        // Comprueba que el Id recibido coincida
        // con la sucursal que se quiere modificar.
        if (id == null || id != sucursal.Id)
        {
            return NotFound();
        }

        // Recupera la sucursal original de la base.
        var sucursalExistente = await _context.Sucursales
            .FirstOrDefaultAsync(s => s.Id == id);

        // Si no existe, devuelve 404.
        if (sucursalExistente == null)
        {
            return NotFound();
        }

        // Comprueba que el nombre no pertenezca
        // a otra sucursal diferente.
        bool nombreRepetido = await _context.Sucursales
            .AnyAsync(s =>
                s.Nombre == sucursal.Nombre &&
                s.Id != sucursal.Id);

        // Si está repetido, agrega un error.
        if (nombreRepetido)
        {
            ModelState.AddModelError(
                nameof(Sucursal.Nombre),
                "Ya existe otra sucursal con ese nombre."
            );
        }

        // El estado Activa no se modifica desde Edit.
        // Se conserva su valor actual en la base.
        ModelState.Remove(nameof(Sucursal.Activa));

        // Si los datos son válidos, actualiza la sucursal.
        if (ModelState.IsValid)
        {
            // Modifica únicamente los datos permitidos.
            sucursalExistente.Nombre = sucursal.Nombre;
            sucursalExistente.Direccion = sucursal.Direccion;
            sucursalExistente.Telefono = sucursal.Telefono;
            sucursalExistente.Email = sucursal.Email;

            try
            {
                // Intenta guardar las modificaciones.
                await _context.SaveChangesAsync();

                // Si se guardó correctamente, vuelve al listado.
                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateConcurrencyException)
            {
                // Comprueba si la sucursal todavía existe.
                if (!SucursalExists(sucursal.Id))
                {
                    return NotFound();
                }

                ModelState.AddModelError(
                    "",
                    "No se pudo guardar porque la sucursal fue modificada por otro proceso."
                );
            }
            catch (DbUpdateException ex) when (ErroresBd.EsClaveDuplicada(ex))
            {
                // mismo caso que en Create: otro empleado guardo el mismo nombre
                // justo antes, y la base rechaza este cambio por el indice unico de Nombre
                // ErroresBd revisa la InnerException de SQL
                ModelState.AddModelError(
                    nameof(Sucursal.Nombre),
                    "Ya existe otra sucursal con ese nombre."
                );
            }
        } // Cierra el if (ModelState.IsValid)

        // Si hubo errores, vuelve al formulario.
        // Conserva el estado real de la sucursal.
        sucursal.Activa = sucursalExistente.Activa;

        return View(sucursal);
    } // Cierra el método Edit POST



    // ============================================
    // GET: SUCURSALES/Delete/5
    // SOLO EMPLEADO
    // ============================================

    // Abre la pantalla de confirmación
    // para desactivar una sucursal.
    [Authorize(Roles = Roles.Empleado)]
    public async Task<IActionResult> Delete(int? id)
    {
        // Verifica que se haya recibido el Id.
        if (id == null)
        {
            return NotFound();
        }

        // Busca la sucursal que se quiere desactivar.
        var sucursal = await _context.Sucursales
            .FirstOrDefaultAsync(s => s.Id == id);

        // Si no existe, devuelve 404.
        if (sucursal == null)
        {
            return NotFound();
        }

        // Muestra Delete.cshtml.
        return View(sucursal);
    }


    // ============================================
    // POST: SUCURSALES/Delete/5
    // BAJA LÓGICA - SOLO EMPLEADO
    // ============================================

    [Authorize(Roles = Roles.Empleado)]
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int? id)
    {
        // Comprueba que exista un Id.
        if (id == null)
        {
            return NotFound();
        }

        // Busca la sucursal correspondiente.
        var sucursal = await _context.Sucursales.FindAsync(id);

        // Si no existe, devuelve 404.
        if (sucursal == null)
        {
            return NotFound();
        }

        // Comprueba si la sucursal tiene productos
        // con cantidad de stock mayor a cero.
        bool tieneStock = await _context.StockItems
            .AnyAsync(si =>
                si.SucursalId == sucursal.Id &&
                si.Cantidad > 0);

        // Si tiene mercadería, no permite deshabilitarla.
        if (tieneStock)
        {
            TempData["SucursalError"] =
                "No se puede deshabilitar la sucursal porque tiene productos con stock disponible.";

            return RedirectToAction(nameof(Index));
        }

        // Si todos los productos tienen cantidad cero,
        // obtiene los registros de StockItem.
        var stockItems = await _context.StockItems
            .Where(si => si.SucursalId == sucursal.Id)
            .ToListAsync();

        try
        {
            // Elimina los registros de stock en cero.
            _context.StockItems.RemoveRange(stockItems);

            // Realiza la baja lógica de la sucursal.
            sucursal.Activa = false;

            // Guarda todos los cambios.
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Informa si ocurre un error al guardar.
            TempData["SucursalError"] =
                "No se pudo deshabilitar la sucursal. Intentá nuevamente.";

            // Vuelve al listado sin confirmar la baja.
            return RedirectToAction(nameof(Index));
        }

        // Si todo salió bien, regresa al listado.
        return RedirectToAction(nameof(Index));
    }



    // ============================================
    // GET: SUCURSALES/Activar/5
    // SOLO EMPLEADO
    // ============================================

    // Abre la pantalla para reactivar una sucursal.
    [Authorize(Roles = Roles.Empleado)]
    public async Task<IActionResult> Activar(int? id)
    {
        // Comprueba que se haya recibido un Id.
        if (id == null)
        {
            return NotFound();
        }

        // Busca la sucursal.
        var sucursal = await _context.Sucursales.FindAsync(id);

        // Si no existe, devuelve 404.
        if (sucursal == null)
        {
            return NotFound();
        }

        // Si ya está activa, vuelve al listado.
        if (sucursal.Activa)
        {
            return RedirectToAction(nameof(Index));
        }

        // Muestra la confirmación de reactivación.
        return View(sucursal);
    }


    // ============================================
    // POST: SUCURSALES/Activar/5
    // SOLO EMPLEADO
    // ============================================

    // Recibe la confirmación para activar la sucursal.
    [Authorize(Roles = Roles.Empleado)]
    [HttpPost, ActionName("Activar")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ActivarConfirmed(int? id)
    {
        // Verifica que se haya recibido el Id.
        if (id == null)
        {
            return NotFound();
        }

        // Busca la sucursal.
        var sucursal = await _context.Sucursales.FindAsync(id);

        // Si no existe, devuelve 404.
        if (sucursal == null)
        {
            return NotFound();
        }

        // Solamente cambia el estado si está inactiva.
        if (!sucursal.Activa)
        {
            try
            {
                // Reactiva la sucursal.
                sucursal.Activa = true;

                // Guarda el cambio.
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                // Informa si ocurrió un problema al activar.
                TempData["SucursalError"] =
        "No se pudo activar la sucursal.";
            }
        }

        // Regresa al listado.
        return RedirectToAction(nameof(Index));
    }


    // ============================================
    // VERIFICAR EXISTENCIA DE SUCURSAL
    // ============================================

    // Comprueba si existe una sucursal con el Id recibido.
    private bool SucursalExists(int? id)
    {
        return _context.Sucursales.Any(s => s.Id == id);
    }
}