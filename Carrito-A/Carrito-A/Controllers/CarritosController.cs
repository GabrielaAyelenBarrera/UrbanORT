
using Carrito_A.Data;
using Carrito_A.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;

[Authorize(Roles = Roles.Cliente)]
public class CarritosController : Controller
{
    private readonly MiDbContext _context;
    private readonly UserManager<Persona> _userManager;

    public CarritosController(
        MiDbContext context,
        UserManager<Persona> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // =====================================
    // MI CARRITO
    // =====================================

    // GET: INDEX CARRITOS
    // Muestra el carrito activo del usuario
    // Es la unica pantalla del carrito: productos, cantidades, precios, total y boton de comprar
    // Se crea solo al registrarse, y se mantiene activo hasta que se compra, 
    // entonces se desactiva y se crea uno nuevo

    public async Task<IActionResult> Index()
    {
        // Obtener el usuario autenticado
        var usuario = await _userManager.GetUserAsync(User);

        if (usuario == null)
        {
            // Si el usuario no esta autenticado, redirige a la pagina de inicio de sesion
            return Challenge();
        }

        // Buscar solamente su carrito activo
        // Se incluye la lista de items y los productos de cada item con:
        // imagen, nombre y si esta activo (vienen de la tabla productos)
        // el precio que se muestra es el ValorUnitario de cada item

        var carrito = await _context.Carritos
                   .Include(c => c.CarritoItems)
                       .ThenInclude(ci => ci.Producto)
                   .FirstOrDefaultAsync(c =>
                       c.ClienteId == usuario.Id &&
                       c.Activo);

        if (carrito == null)
        {
            return NotFound("No se encontró un carrito activo");
        }

        return View(carrito);
    }
}