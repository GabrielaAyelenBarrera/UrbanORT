using Carrito_A.Data;
using Carrito_A.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks;

[Authorize(Roles = Roles.Empleado)]
public class PersonasController : Controller
{
    private readonly MiDbContext _context;

    public PersonasController(MiDbContext context)
    {
        _context = context;
    }

    // GET: PERSONAS
    public async Task<IActionResult> Index()
    {
        return View(await _context.Personas.ToListAsync());
    }

    // GET: PERSONAS/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var persona = await _context.Personas
            .FirstOrDefaultAsync(m => m.Id == id);
        if (persona == null)
        {
            return NotFound();
        }

        return View(persona);
    }

    // Persona es la clase base: las altas y modificaciones se hacen desde Clientes y Empleados,
    // que son los que tienen rol y contraseña.
}