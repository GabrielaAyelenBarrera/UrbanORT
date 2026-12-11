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
using System.Threading.Tasks;

[Authorize(Roles = Roles.Empleado)]
public class ClientesController : Controller
{
    private readonly MiDbContext _context;
    private readonly UserManager<Persona> _userManager;
    private readonly RoleManager<IdentityRole<int>> _roleManager;

    public ClientesController(
        MiDbContext context,
        UserManager<Persona> userManager,
        RoleManager<IdentityRole<int>> roleManager)
    {
        _context = context;
        _userManager = userManager;
        _roleManager = roleManager;
    }

    // GET: Clientes
    // buscar: texto a buscar en nombre, apellido, DNI, CUIT/CUIL o correo
    // orden: "apellido" (por defecto) o "reciente"
    public async Task<IActionResult> Index(string buscar, string orden)
    {
        var clientes = _context.Clientes.AsQueryable();

        if (!string.IsNullOrWhiteSpace(buscar))
        {
            buscar = buscar.Trim();

            clientes = clientes.Where(c =>
                c.Nombre.Contains(buscar) ||
                c.Apellido.Contains(buscar) ||
                c.DNI.Contains(buscar) ||
                c.IdentificacionUnica.Contains(buscar) ||
                c.Email.Contains(buscar));
        }

        clientes = orden switch
        {
            "reciente" => clientes.OrderByDescending(c => c.FechaAlta),
            _ => clientes.OrderBy(c => c.Apellido).ThenBy(c => c.Nombre)
        };

        ViewData["Buscar"] = buscar;
        ViewData["Orden"] = orden;

        return View(await clientes.ToListAsync());
    }

    // GET: Clientes/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var cliente = await _context.Clientes
            .FirstOrDefaultAsync(m => m.Id == id);

        if (cliente == null)
        {
            return NotFound();
        }

        return View(cliente);
    }

    // GET: Clientes/Create
    public IActionResult Create()
    {
        return View();
    }

    // POST: Clientes/Create
    // Alta de un cliente hecha por un empleado: contraseña definida por
    // el sistema, rol Cliente y carrito activo. No inicia sesión.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("UserName,Nombre,Apellido,DNI,Telefono,Direccion,Email,IdentificacionUnica")]
        Cliente cliente)
    {
        cliente.FechaAlta = DateTime.Now;

        // Persona.DNI no se puede repetir
        if (await _context.Personas.AnyAsync(p => p.DNI == cliente.DNI))
        {
            ModelState.AddModelError(nameof(Cliente.DNI), "Ya existe una persona con ese DNI.");
        }

        // El CUIT/CUIL tampoco puede repetirse
        if (await _context.Clientes.AnyAsync(c => c.IdentificacionUnica == cliente.IdentificacionUnica))
        {
            ModelState.AddModelError(
                nameof(Cliente.IdentificacionUnica),
                "Ya existe un cliente con ese CUIT/CUIL.");
        }

        if (!ModelState.IsValid)
        {
            return View(cliente);
        }

        IdentityResult resultado;

        try
        {
            resultado = await _userManager.CreateAsync(cliente, Roles.PasswordPorDefecto);
        }
        catch (DbUpdateException ex) when (ErroresBd.EsClaveDuplicada(ex))
        {
            // Puede ocurrir si otro empleado cargó el mismo dato
            // justo en el mismo momento
            ErroresBd.AgregarErrorDuplicado(ModelState, ex);
            return View(cliente);
        }

        if (resultado.Succeeded)
        {
            await Roles.AsegurarRolAsync(_roleManager, Roles.Cliente);
            await _userManager.AddToRoleAsync(cliente, Roles.Cliente);

            // Todo cliente tiene un carrito activo desde el alta
            _context.Carritos.Add(new Carrito
            {
                ClienteId = cliente.Id,
                Activo = true
            });
            await _context.SaveChangesAsync();

            TempData["Mensaje"] = "El cliente se creó correctamente.";

            return RedirectToAction(nameof(Index));
        }

        foreach (var error in resultado.Errors)
        {
            ModelState.AddModelError(string.Empty, error.Description);
        }

        return View(cliente);
    }

    // GET: Clientes/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var cliente = await _context.Clientes.FindAsync(id);

        if (cliente == null)
        {
            return NotFound();
        }

        return View(ArmarEdicion(cliente));
    }

    // POST: Clientes/Edit/5
    // Solo se toman los campos del ViewModel: usuario, correo y DNI
    // no se pueden modificar desde acá
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int? id, EditarClienteViewModel datos)
    {
        if (id == null || id != datos.Id)
        {
            return NotFound();
        }

        var cliente = await _context.Clientes
            .FirstOrDefaultAsync(c => c.Id == id);

        if (cliente == null)
        {
            return NotFound();
        }

        // El CUIT/CUIL no se puede repetir en otro cliente
        if (await _context.Clientes.AnyAsync(c =>
                c.IdentificacionUnica == datos.IdentificacionUnica &&
                c.Id != datos.Id))
        {
            ModelState.AddModelError(
                nameof(EditarClienteViewModel.IdentificacionUnica),
                "Ya existe un cliente con ese CUIT/CUIL.");
        }

        if (!ModelState.IsValid)
        {
            return View(ArmarEdicion(cliente, datos));
        }

        cliente.Nombre = datos.Nombre;
        cliente.Apellido = datos.Apellido;
        cliente.Telefono = datos.Telefono;
        cliente.Direccion = datos.Direccion;
        cliente.IdentificacionUnica = datos.IdentificacionUnica;

        IdentityResult resultado;

        try
        {
            // UserManager recalcula los campos normalizados de Identity
            resultado = await _userManager.UpdateAsync(cliente);
        }
        catch (DbUpdateException ex) when (ErroresBd.EsClaveDuplicada(ex))
        {
            ErroresBd.AgregarErrorDuplicado(ModelState, ex);
            return View(ArmarEdicion(cliente, datos));
        }

        if (!resultado.Succeeded)
        {
            foreach (var error in resultado.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return View(ArmarEdicion(cliente, datos));
        }

        TempData["Mensaje"] = "Los datos del cliente se actualizaron correctamente.";

        return RedirectToAction(nameof(Index));
    }

    // =====================================
    // AUXILIARES
    // =====================================

    // Arma el ViewModel de edición. Si se pasan los datos del formulario
    // (porque hubo errores), se conservan los valores que escribió el usuario;
    // los campos de solo lectura siempre salen de la base.
    private static EditarClienteViewModel ArmarEdicion(
        Cliente cliente,
        EditarClienteViewModel datos = null)
    {
        return new EditarClienteViewModel
        {
            Id = cliente.Id,
            UserName = cliente.UserName,
            Email = cliente.Email,
            DNI = cliente.DNI,
            Nombre = datos?.Nombre ?? cliente.Nombre,
            Apellido = datos?.Apellido ?? cliente.Apellido,
            Telefono = datos?.Telefono ?? cliente.Telefono,
            Direccion = datos?.Direccion ?? cliente.Direccion,
            IdentificacionUnica = datos?.IdentificacionUnica ?? cliente.IdentificacionUnica
        };
    }
}