using Carrito_A.Data;
using Carrito_A.Helpers;
using Carrito_A.Models;
using Carrito_A.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Security.Claims;
using System.Threading.Tasks;

namespace Carrito_A.Controllers
{
    public class AccountController : Controller
    {
        private readonly MiDbContext _context;
        private readonly UserManager<Persona> _userManager;
        private readonly SignInManager<Persona> _signInManager;
        private readonly RoleManager<IdentityRole<int>> _roleManager;

        public AccountController(
            MiDbContext context,
            UserManager<Persona> userManager,
            SignInManager<Persona> signInManager,
            RoleManager<IdentityRole<int>> roleManager)
        {
            _context = context;
            _userManager = userManager;
            _signInManager = signInManager;
            _roleManager = roleManager;
        }

        // =====================================
        // REGISTRO DE CLIENTES
        // =====================================

        [HttpGet]
        public IActionResult Registrar()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Registrar(
            RegistroViewModel datosFormulario)
        {
            // Persona.DNI no se puede repetir
            if (await _context.Personas.AnyAsync(
                p => p.DNI == datosFormulario.DNI))
            {
                ModelState.AddModelError(
                    nameof(RegistroViewModel.DNI),
                    "Ya existe una persona con ese DNI.");
            }

            // el CUIT/CUIL tampoco se puede repetir entre clientes
            if (await _context.Clientes.AnyAsync(
                c => c.IdentificacionUnica == datosFormulario.IdentificacionUnica))
            {
                ModelState.AddModelError(
                    nameof(RegistroViewModel.IdentificacionUnica),
                    "Ya existe un cliente con ese CUIT/CUIL.");
            }

            // el correo es tambien el usuario para iniciar sesion, no se puede repetir
            // se controla aca para mostrar el mensaje en castellano debajo del campo
            if (await _userManager.FindByEmailAsync(datosFormulario.Email) != null)
            {
                ModelState.AddModelError(
                    nameof(RegistroViewModel.Email),
                    "Ya existe una cuenta con ese correo electrónico.");
            }

            if (ModelState.IsValid)
            {
                var cliente = new Cliente
                {
                    // Usamos el Email también como UserName
                    UserName = datosFormulario.Email,
                    Email = datosFormulario.Email,

                    Nombre = datosFormulario.Nombre,
                    Apellido = datosFormulario.Apellido,
                    DNI = datosFormulario.DNI,
                    Telefono = datosFormulario.Telefono,
                    Direccion = datosFormulario.Direccion,
                    IdentificacionUnica = datosFormulario.IdentificacionUnica,

                    FechaAlta = DateTime.Now
                };

                IdentityResult resultado;

                // UserManager crea el usuario y genera
                // el hash de la contraseña
                // try/catch por los indices unicos de DNI y CUIT/CUIL:
                // los AnyAsync de arriba controlan antes de guardar, pero si dos personas
                // se registran con el mismo dato al mismo tiempo, las dos pasan ese control
                // y la base rechaza la segunda con un error de clave duplicada
                try
                {
                    resultado = await _userManager.CreateAsync(
                        cliente,
                        datosFormulario.Password);
                }
                catch (DbUpdateException ex) when (ErroresBd.EsClaveDuplicada(ex))
                {
                    // ErroresBd revisa la InnerException de SQL y agrega
                    // el mensaje en castellano debajo del campo repetido
                    ErroresBd.AgregarErrorDuplicado(ModelState, ex);
                    return View(datosFormulario);
                }

                if (resultado.Succeeded)
                {
                    // La auto-registración es exclusiva para clientes
                    await Roles.AsegurarRolAsync(
                        _roleManager,
                        Roles.Cliente);

                    await _userManager.AddToRoleAsync(
                        cliente,
                        Roles.Cliente);

                    // Crear carrito activo automáticamente
                    _context.Carritos.Add(new Carrito
                    {
                        ClienteId = cliente.Id,
                        Activo = true
                    });

                    await _context.SaveChangesAsync();

                    // Iniciar sesión automáticamente
                    await _signInManager.SignInAsync(
                        cliente,
                        isPersistent: false);

                    return RedirectToAction("Index", "Home");
                }

                // Mostrar errores de Identity
                foreach (var error in resultado.Errors)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        error.Description);
                }
            }

            return View(datosFormulario);
        }

        // =====================================
        // INICIO DE SESIÓN
        // =====================================

        // returnUrl: página a la que el usuario quería entrar antes de que
        // se le pida iniciar sesión (la completa Identity automáticamente)
        [HttpGet]
        public IActionResult IniciarSesion(string returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> IniciarSesion(
            LoginViewModel datosFormulario,
            string returnUrl = null)
        {
            if (ModelState.IsValid)
            {
                // Buscar usuario por Email
                var persona = await _userManager.FindByEmailAsync(
                    datosFormulario.Email);

                if (persona != null)
                {
                    var resultado =
                        await _signInManager.PasswordSignInAsync(
                            persona.UserName,
                            datosFormulario.Password,
                            isPersistent: false,
                            lockoutOnFailure: false
                        );

                    if (resultado.Succeeded)
                    {
                        // Volver a la página de origen (solo si es una URL del propio sitio)
                        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                        {
                            return LocalRedirect(returnUrl);
                        }

                        return RedirectToAction("Index", "Home");
                    }
                }

                ModelState.AddModelError(
                    string.Empty,
                    "La combinación de usuario y contraseña no es correcta.");
            }

            // Si hubo error, se conserva la URL de retorno para el próximo intento
            ViewData["ReturnUrl"] = returnUrl;
            return View(datosFormulario);
        }

        // =====================================
        // CIERRE DE SESIÓN
        // =====================================

        public async Task<IActionResult> CerrarSesion()
        {
            await _signInManager.SignOutAsync();

            return RedirectToAction("Index", "Home");
        }

        // =====================================
        // MI PERFIL (SOLO CLIENTES)
        // El cliente solo puede actualizar teléfono y dirección.
        // Email, DNI, Nombre, Apellido y CUIT/CUIL no se pueden modificar.
        // =====================================

        [HttpGet]
        [Authorize(Roles = Roles.Cliente)]
        public async Task<IActionResult> MiPerfil()
        {
            var cliente = await ObtenerClienteActualAsync();

            if (cliente == null)
            {
                return NotFound();
            }

            return View(ArmarPerfil(cliente));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = Roles.Cliente)]
        public async Task<IActionResult> MiPerfil(PerfilClienteViewModel datosFormulario)
        {
            var cliente = await ObtenerClienteActualAsync();

            if (cliente == null)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                // Solo se toman los dos campos permitidos
                cliente.Telefono = datosFormulario.Telefono;
                cliente.Direccion = datosFormulario.Direccion;

                var resultado = await _userManager.UpdateAsync(cliente);

                if (resultado.Succeeded)
                {
                    TempData["Mensaje"] = "Tus datos de contacto se actualizaron correctamente.";
                    return RedirectToAction(nameof(MiPerfil));
                }

                foreach (var error in resultado.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
            }

            // Los datos de solo lectura no vienen del formulario: se vuelven a cargar
            var perfil = ArmarPerfil(cliente);
            perfil.Telefono = datosFormulario.Telefono;
            perfil.Direccion = datosFormulario.Direccion;

            return View(perfil);
        }

        // =====================================
        // ACCESO DENEGADO
        // =====================================

        [HttpGet]
        [AllowAnonymous]
        public IActionResult AccessDenied()
        {
            return View();
        }

        // =====================================
        // AUXILIARES
        // =====================================

        // Cliente que tiene la sesión iniciada
        private async Task<Cliente> ObtenerClienteActualAsync()
        {
            int id = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));

            return await _context.Clientes.FirstOrDefaultAsync(c => c.Id == id);
        }

        private PerfilClienteViewModel ArmarPerfil(Cliente cliente)
        {
            return new PerfilClienteViewModel
            {
                Nombre = cliente.Nombre,
                Apellido = cliente.Apellido,
                DNI = cliente.DNI,
                Email = cliente.Email,
                IdentificacionUnica = cliente.IdentificacionUnica,
                Telefono = cliente.Telefono,
                Direccion = cliente.Direccion
            };
        }
    }
}