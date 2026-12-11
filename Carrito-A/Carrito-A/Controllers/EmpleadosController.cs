using Carrito_A.Data;
using Carrito_A.Helpers;
using Carrito_A.Models;
using Carrito_A.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

[Authorize(Roles = Roles.Empleado)]
public class EmpleadosController : Controller
{
    // Cantidad de veces que se reintenta el alta si dos empleados
    // se crean al mismo tiempo y reciben el mismo legajo
    private const int IntentosAlta = 3;

    private readonly MiDbContext _context;
    private readonly UserManager<Persona> _userManager;
    private readonly RoleManager<IdentityRole<int>> _roleManager;

    public EmpleadosController(
        MiDbContext context,
        UserManager<Persona> userManager,
        RoleManager<IdentityRole<int>> roleManager)
    {
        _context = context;
        _userManager = userManager;
        _roleManager = roleManager;
    }

    // GET: Empleados
    // buscar: texto a buscar en legajo, nombre, apellido, DNI o correo
    // orden: "legajo" (por defecto), "apellido" o "reciente"
    public async Task<IActionResult> Index(string buscar, string orden)
    {
        var empleados = _context.Empleados.AsQueryable();

        if (!string.IsNullOrWhiteSpace(buscar))
        {
            buscar = buscar.Trim();

            empleados = empleados.Where(e =>
                e.Legajo.Contains(buscar) ||
                e.Nombre.Contains(buscar) ||
                e.Apellido.Contains(buscar) ||
                e.DNI.Contains(buscar) ||
                e.Email.Contains(buscar));
        }

        empleados = orden switch
        {
            "apellido" => empleados.OrderBy(e => e.Apellido).ThenBy(e => e.Nombre),
            "reciente" => empleados.OrderByDescending(e => e.FechaAlta),
            _ => empleados.OrderBy(e => e.Legajo)
        };

        // La vista los usa para recordar lo que escribió el usuario
        ViewData["Buscar"] = buscar;
        ViewData["Orden"] = orden;

        return View(await empleados.ToListAsync());
    }

    // GET: Empleados/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var empleado = await _context.Empleados
            .FirstOrDefaultAsync(m => m.Id == id);

        if (empleado == null)
        {
            return NotFound();
        }

        return View(empleado);
    }

    // GET: Empleados/Create
    public IActionResult Create()
    {
        return View();
    }

    // POST: Empleados/Create
    // El empleado nuevo recibe la contraseña definida por el sistema
    // y el rol Empleado. El legajo lo genera el sistema.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("UserName,Nombre,Apellido,DNI,Telefono,Direccion,Email")]
        Empleado empleado)
    {
        empleado.FechaAlta = DateTime.Now;

        // El legajo no viene del formulario
        ModelState.Remove(nameof(Empleado.Legajo));

        // Persona.DNI no se puede repetir
        if (await _context.Personas.AnyAsync(p => p.DNI == empleado.DNI))
        {
            ModelState.AddModelError(nameof(Empleado.DNI), "Ya existe una persona con ese DNI.");
        }

        if (!ModelState.IsValid)
        {
            return View(empleado);
        }

        for (int intento = 1; intento <= IntentosAlta; intento++)
        {
            empleado.Legajo = await GenerarLegajoAsync();

            try
            {
                var resultado = await _userManager.CreateAsync(empleado, Roles.PasswordPorDefecto);

                if (resultado.Succeeded)
                {
                    await Roles.AsegurarRolAsync(_roleManager, Roles.Empleado);
                    await _userManager.AddToRoleAsync(empleado, Roles.Empleado);

                    TempData["Mensaje"] = "El empleado se creó correctamente.";
                    return RedirectToAction(nameof(Index));
                }

                foreach (var error in resultado.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }

                return View(empleado);
            }
            catch (DbUpdateException ex) when (ErroresBd.EsClaveDuplicada(ex))
            {
                // El intento fallido deja la entidad en el contexto:
                // se la saca para poder reintentar con otro legajo
                _context.Entry(empleado).State = EntityState.Detached;

                bool esLegajo = ErroresBd.CampoDuplicado(ex) == "Legajo";

                // Si se repitió el legajo (alta simultánea de otro empleado)
                // se genera el siguiente y se vuelve a intentar
                if (esLegajo && intento < IntentosAlta)
                {
                    continue;
                }

                ErroresBd.AgregarErrorDuplicado(ModelState, ex);
                return View(empleado);
            }
        }

        return View(empleado);
    }

    // GET: Empleados/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var empleado = await _context.Empleados.FindAsync(id);

        if (empleado == null)
        {
            return NotFound();
        }

        return View(ArmarEdicion(empleado));
    }

    // POST: Empleados/Edit/5
    // Solo se toman los campos del ViewModel: el resto no se puede modificar
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int? id, EditarEmpleadoViewModel datos)
    {
        if (id == null || id != datos.Id)
        {
            return NotFound();
        }

        var empleado = await _context.Empleados
            .FirstOrDefaultAsync(e => e.Id == id);

        if (empleado == null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            // Los datos de solo lectura no vienen del formulario:
            // se vuelven a cargar desde la base
            var edicion = ArmarEdicion(empleado);
            edicion.Nombre = datos.Nombre;
            edicion.Apellido = datos.Apellido;
            edicion.Telefono = datos.Telefono;
            edicion.Direccion = datos.Direccion;

            return View(edicion);
        }

        empleado.Nombre = datos.Nombre;
        empleado.Apellido = datos.Apellido;
        empleado.Telefono = datos.Telefono;
        empleado.Direccion = datos.Direccion;

        // UserManager recalcula los campos normalizados de Identity
        var resultado = await _userManager.UpdateAsync(empleado);

        if (!resultado.Succeeded)
        {
            foreach (var error in resultado.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            var edicion = ArmarEdicion(empleado);
            edicion.Nombre = datos.Nombre;
            edicion.Apellido = datos.Apellido;
            edicion.Telefono = datos.Telefono;
            edicion.Direccion = datos.Direccion;

            return View(edicion);
        }

        TempData["Mensaje"] = "Los datos del empleado se actualizaron correctamente.";
        return RedirectToAction(nameof(Index));
    }

    // GET: Empleados/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var empleado = await _context.Empleados
            .FirstOrDefaultAsync(m => m.Id == id);

        if (empleado == null)
        {
            return NotFound();
        }

        // Un empleado no puede eliminar su propia cuenta
        if (EsElUsuarioActual(empleado.Id))
        {
            TempData["Error"] = "No podés eliminar tu propia cuenta.";
            return RedirectToAction(nameof(Index));
        }

        return View(empleado);
    }

    // POST: Empleados/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var empleado = await _context.Empleados.FindAsync(id);

        if (empleado == null)
        {
            return NotFound();
        }

        // Se vuelve a comprobar en el POST: no alcanza con ocultar el botón.
        // Como quien elimina es siempre un empleado distinto del eliminado,
        // el sistema nunca se queda sin empleados.
        if (EsElUsuarioActual(empleado.Id))
        {
            TempData["Error"] = "No podés eliminar tu propia cuenta.";
            return RedirectToAction(nameof(Index));
        }

        var resultado = await _userManager.DeleteAsync(empleado);

        if (resultado.Succeeded)
        {
            TempData["Mensaje"] = "El empleado se eliminó correctamente.";
        }
        else
        {
            TempData["Error"] = "No se pudo eliminar al empleado.";
        }

        return RedirectToAction(nameof(Index));
    }

    // =====================================
    // AUXILIARES
    // =====================================

    // Indica si el Id corresponde al usuario que tiene la sesión iniciada
    private bool EsElUsuarioActual(int id)
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);

        return int.TryParse(claim, out int miId) && miId == id;
    }

    // Arma el ViewModel de edición con los datos actuales del empleado
    private static EditarEmpleadoViewModel ArmarEdicion(Empleado empleado)
    {
        return new EditarEmpleadoViewModel
        {
            Id = empleado.Id,
            Legajo = empleado.Legajo,
            UserName = empleado.UserName,
            Email = empleado.Email,
            DNI = empleado.DNI,
            Nombre = empleado.Nombre,
            Apellido = empleado.Apellido,
            Telefono = empleado.Telefono,
            Direccion = empleado.Direccion
        };
    }

    // Genera el siguiente legajo con UNA sola consulta: busca el último
    // (el formato EMP-0001 tiene ancho fijo, así que el orden alfabético
    // coincide con el numérico) y le suma 1.
    private async Task<string> GenerarLegajoAsync()
    {
        var ultimo = await _context.Empleados
            .OrderByDescending(e => e.Legajo)
            .Select(e => e.Legajo)
            .FirstOrDefaultAsync();

        int numero = 0;

        if (!string.IsNullOrEmpty(ultimo) && ultimo.StartsWith("EMP-"))
        {
            int.TryParse(ultimo.Substring(4), out numero);
        }

        return $"EMP-{(numero + 1):D4}";
    }
}