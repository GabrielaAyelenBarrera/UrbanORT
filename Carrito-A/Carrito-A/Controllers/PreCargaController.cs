using Carrito_A.Data;
using Carrito_A.Models;
// Permite comprobar el entorno de ejecución.
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using System;
// List: para crear la lista de items del carrito en CrearCompras
using System.Collections.Generic;
using System.Linq;
// Permite identificar solicitudes locales.
using System.Net;
using System.Threading.Tasks;
namespace Carrito_A.Controllers
{
    public class PreCargaController : Controller
    {


        private readonly MiDbContext _context;
        private readonly UserManager<Persona> _userManager;
        private readonly RoleManager<IdentityRole<int>> _roleManager;

        // Permite acceder a los datos del ambiente de trabajo, como la ruta de wwwroot
        private readonly IWebHostEnvironment _environment;

        // Constructor: recibe las dependencias necesarias
        // para acceder a la base de datos, Identity
        // y el entorno de ejecución.
        public PreCargaController(
            MiDbContext context,
            UserManager<Persona> userManager,
            RoleManager<IdentityRole<int>> roleManager,
            IWebHostEnvironment environment)
        {
            _context = context;
            _userManager = userManager;
            _roleManager = roleManager;
            _environment = environment;
        }


        // =====================================================
        // ACCIÓN QUE EJECUTA LA PRECARGA
        // SOLO DESARROLLO Y SOLICITUDES LOCALES
        // Se invoca desde el botón "Precargar datos" del Home.
        // =====================================================

        // Recibe una solicitud POST con token antifalsificación.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Seed()
        {
            // Comprueba que la aplicación esté ejecutándose
            // en el entorno de desarrollo.
            if (!_environment.IsDevelopment())
            {
                return NotFound();
            }

            // Obtiene la dirección IP desde la cual
            // se está realizando la solicitud.
            var ip = HttpContext.Connection.RemoteIpAddress;

            // Comprueba que la solicitud venga
            // desde la misma computadora.
            if (ip == null || !IPAddress.IsLoopback(ip))
            {
                return NotFound();
            }

            try
            {
                // Los roles se crean primero porque
                // los usuarios dependen de ellos.
                await CrearRoles();

                // Categorías y marcas se crean antes
                // que los productos.
                await CrearCategorias();
                await CrearMarcas();

                // Carga los productos iniciales.
                await CrearProductos();

                // Crea los empleados.
                await CrearEmpleados();

                // Crea los clientes.
                await CrearClientes();

                // Crea los carritos activos.
                await CrearCarritos();

                // Crea las sucursales iniciales.
                await CrearSucursales();

                // Crea las relaciones entre productos
                // y sucursales, con cantidades iniciales.
                await CrearStockItems();

                // Genera compras de ejemplo.
                await CrearCompras();

                // Mensaje de éxito que se muestra en el Home.
                // TempData sobrevive a la redirección (ViewBag no).
                TempData["Mensaje"] = "La precarga se realizó correctamente.";
            }
            catch (Exception)
            {
                // Si algo falla al cargar los datos, se informa en el Home
                // en vez de mostrar la pantalla de error.
                TempData["Error"] =
                    "No se pudo completar la precarga";
            }

            // Regresa al inicio, donde se muestra el resultado.
            return RedirectToAction("Index", "Home");
        }


        // =====================================================
        // PRECARGA DE ROLES
        // =====================================================

        private async Task CrearRoles()
        {
            await Roles.AsegurarRolAsync(_roleManager, Roles.Cliente);
            await Roles.AsegurarRolAsync(_roleManager, Roles.Empleado);
        }


        // =====================================================
        // PRECARGA DE CATEGORIAS
        // =====================================================

        private async Task CrearCategorias()
        {
            var categoriasSeed = new[]
            {
                new Categoria
                {
                    Nombre = "Remeras",
                    Descripcion = "Remeras de distintos estilos y talles."
                },
                new Categoria
                {
                    Nombre = "Pantalones",
                    Descripcion = "Jeans, pantalones y joggers."
                },
                new Categoria
                {
                    Nombre = "Buzos",
                    Descripcion = "Buzos y prendas de abrigo."
                },
                new Categoria
                {
                    Nombre = "Camperas",
                    Descripcion = "Camperas de temporada."
                }
            };

            foreach (var categoria in categoriasSeed)
            {
                bool existe = await _context.Categorias
                    .AnyAsync(c => c.Nombre == categoria.Nombre);

                if (!existe)
                {
                    _context.Categorias.Add(categoria);
                }
            }

            await _context.SaveChangesAsync();
        }


        // =====================================================
        // PRECARGA DE MARCAS
        // =====================================================

        private async Task CrearMarcas()
        {
            var marcasSeed = new[]
            {
                new Marca
                {
                    Nombre = "Nike",
                    Descripcion = "Indumentaria deportiva."
                },
                new Marca
                {
                    Nombre = "Adidas",
                    Descripcion = "Ropa y accesorios deportivos."
                },
                new Marca
                {
                    Nombre = "Levi's",
                    Descripcion = "Indumentaria y jeans."
                },
                new Marca
                {
                    Nombre = "Puma",
                    Descripcion = "Ropa deportiva y urbana."
                }
            };

            foreach (var marca in marcasSeed)
            {
                bool existe = await _context.Marcas
                    .AnyAsync(m => m.Nombre == marca.Nombre);

                if (!existe)
                {
                    _context.Marcas.Add(marca);
                }
            }

            await _context.SaveChangesAsync();
        }


        // =====================================================
        // PRECARGA DE SUCURSALES
        // =====================================================
        private async Task CrearSucursales()
        {
            // SUCURSAL CENTRO
            if (!await _context.Sucursales
                .AnyAsync(s => s.Nombre == "Sucursal Centro"))
            {
                _context.Sucursales.Add(new Sucursal
                {
                    Nombre = "Sucursal Centro",
                    Direccion = "Av. Corrientes 1234",
                    Telefono = "01145559847",
                    Email = "centro@carrito.com",
                    Activa = true
                });
            }

            // SUCURSAL NORTE
            if (!await _context.Sucursales
                .AnyAsync(s => s.Nombre == "Sucursal Norte"))
            {
                _context.Sucursales.Add(new Sucursal
                {
                    Nombre = "Sucursal Norte",
                    Direccion = "Av. Cabildo 2500",
                    Telefono = "01145559848",
                    Email = "norte@carrito.com",
                    Activa = true
                });
            }

            // SUCURSAL SUR
            if (!await _context.Sucursales
                .AnyAsync(s => s.Nombre == "Sucursal Sur"))
            {
                _context.Sucursales.Add(new Sucursal
                {
                    Nombre = "Sucursal Sur",
                    Direccion = "Av. Mitre 1500",
                    Telefono = "01145559849",
                    Email = "sur@carrito.com",
                    Activa = true
                });
            }

            // Guardar sucursales antes de generar el stock
            await _context.SaveChangesAsync();
        }

        // =====================================================
        // PRECARGA DE STOCK ITEMS
        // =====================================================
        private async Task CrearStockItems()
        {
            // Buscar las sucursales previamente cargadas
            var sucursales = await _context.Sucursales
                .Where(s => s.Nombre == "Sucursal Centro"
                         || s.Nombre == "Sucursal Norte"
                         || s.Nombre == "Sucursal Sur")
                .OrderBy(s => s.Id)
                .ToListAsync();

            // Buscar todos los productos existentes
            var productos = await _context.Productos
                .OrderBy(p => p.Id)
                .ToListAsync();

            // Verificar que existan sucursales y productos

            if (sucursales.Count == 0)
            {
                throw new InvalidOperationException(
                    "No se encontraron las sucursales precargadas.");
            }

            if (productos.Count == 0)
            {
                throw new InvalidOperationException(
                    "No existen productos cargados. Debe realizarse primero la precarga de Producto.");
            }


            // cantidades para que el stock sea variado:
            // hay ceros para ver "Sin stock" en la ficha y en la compra,
            // y cantidades chicas y grandes
            int[] cantidades = { 0, 5, 12, 0, 20, 3, 8 };

            // posicion: cuenta cada StockItem que se recorre,
            // con ella se elige la cantidad del arreglo (con % vuelve a empezar al llegar al final)
            int posicion = 0;

            // Recorrer cada sucursal
            foreach (var sucursal in sucursales)
            {
                // Recorrer cada producto
                foreach (var producto in productos)
                {
                    int cantidad = cantidades[posicion % cantidades.Length];
                    posicion++;

                    // este producto queda sin stock en todas las sucursales,
                    // para mostrar el caso en que no se puede comprar en ningun lado
                    if (producto.Nombre == "Remera Levi's")
                    {
                        cantidad = 0;
                    }

                    // Verificar que no exista la combinación
                    // SucursalId + ProductoId

                    bool existe = await _context.StockItems
                        .AnyAsync(si =>
                            si.SucursalId == sucursal.Id &&
                            si.ProductoId == producto.Id);

                    // Si no existe, agregar el stock
                    if (!existe)
                    {
                        _context.StockItems.Add(new StockItem
                        {
                            SucursalId = sucursal.Id,
                            ProductoId = producto.Id,
                            Cantidad = cantidad
                        });
                    }
                }
            }

            // Guardar los registros de StockItem
            await _context.SaveChangesAsync();
        }

        // =====================================================
        // PRECARGA DE PRODUCTOS
        // =====================================================

        private async Task CrearProductos()
        {
            // Buscar las categorías por nombre
            var remeras = await _context.Categorias
                .FirstAsync(c => c.Nombre == "Remeras");

            var pantalones = await _context.Categorias
                .FirstAsync(c => c.Nombre == "Pantalones");

            var buzos = await _context.Categorias
                .FirstAsync(c => c.Nombre == "Buzos");

            var camperas = await _context.Categorias
                .FirstAsync(c => c.Nombre == "Camperas");

            // Buscar las marcas por nombre
            var nike = await _context.Marcas
                .FirstAsync(m => m.Nombre == "Nike");

            var adidas = await _context.Marcas
                .FirstAsync(m => m.Nombre == "Adidas");

            var levis = await _context.Marcas
                .FirstAsync(m => m.Nombre == "Levi's");

            var puma = await _context.Marcas
                .FirstAsync(m => m.Nombre == "Puma");

            // Productos para la precarga
            // 16 productos: 4 por categoria, uno de cada marca
            // las imagenes son archivos reales guardados en wwwroot/images/productos
            // (se usa una ruta local y no un link de internet porque la validacion de Imagen no acepta ":"
            // y asi se ven aunque no haya internet)
            var productosSeed = new[]
            {
                // CrearCompras arma las compras de ejemplo con los primeros productos
                new Producto
                {
                    Activo = true,
                    Nombre = "Remera Nike",
                    Descripcion = "Remera deportiva de algodón.",
                    PrecioVigente = 25000,
                    CategoriaId = remeras.Id,
                    MarcaId = nike.Id,
                    Imagen = "/images/productos/remera-nike.jpg"
                },

                new Producto
                {
                    Activo = true,
                    Nombre = "Remera Adidas",
                    Descripcion = "Remera urbana de manga corta.",
                    PrecioVigente = 28000,
                    CategoriaId = remeras.Id,
                    MarcaId = adidas.Id,
                    Imagen = "/images/productos/remera-adidas.jpg"
                },

                new Producto
                {
                    Activo = true,
                    Nombre = "Jean Levi's",
                    Descripcion = "Jean clásico de corte regular.",
                    PrecioVigente = 85000,
                    CategoriaId = pantalones.Id,
                    MarcaId = levis.Id,
                    Imagen = "/images/productos/jean-levis.jpg"
                },

                new Producto
                {
                    Activo = true,
                    Nombre = "Jogger Puma",
                    Descripcion = "Pantalón deportivo de algodón.",
                    PrecioVigente = 45000,
                    CategoriaId = pantalones.Id,
                    MarcaId = puma.Id,
                    Imagen = "/images/productos/jogger-puma.jpg"
                },

                new Producto
                {
                    Activo = true,
                    Nombre = "Buzo Adidas",
                    Descripcion = "Buzo deportivo con capucha.",
                    PrecioVigente = 65000,
                    CategoriaId = buzos.Id,
                    MarcaId = adidas.Id,
                    Imagen = "/images/productos/buzo-adidas.jpg"
                },

                new Producto
                {
                    Activo = true,
                    Nombre = "Campera Nike",
                    Descripcion = "Campera deportiva de abrigo.",
                    PrecioVigente = 95000,
                    CategoriaId = camperas.Id,
                    MarcaId = nike.Id,
                    Imagen = "/images/productos/campera-nike.jpg"
                },

                // el resto de los productos, para completar 4 por categoria

                // REMERAS
                new Producto
                {
                    Activo = true,
                    Nombre = "Remera Puma",
                    Descripcion = "Remera de algodón con logo estampado.",
                    PrecioVigente = 23000,
                    CategoriaId = remeras.Id,
                    MarcaId = puma.Id,
                    Imagen = "/images/productos/remera-puma.jpg"
                },

                // queda sin stock en todas las sucursales (ver CrearStockItems)
                new Producto
                {
                    Activo = true,
                    Nombre = "Remera Levi's",
                    Descripcion = "Remera clásica de algodón con logo bordado.",
                    PrecioVigente = 30000,
                    CategoriaId = remeras.Id,
                    MarcaId = levis.Id,
                    Imagen = "/images/productos/remera-levis.jpg"
                },

                // PANTALONES
                new Producto
                {
                    Activo = true,
                    Nombre = "Jogger Nike",
                    Descripcion = "Jogger de friza con puños elastizados.",
                    PrecioVigente = 52000,
                    CategoriaId = pantalones.Id,
                    MarcaId = nike.Id,
                    Imagen = "/images/productos/jogger-nike.jpg"
                },

                new Producto
                {
                    Activo = true,
                    Nombre = "Pantalón Adidas",
                    Descripcion = "Pantalón deportivo con tres tiras laterales.",
                    PrecioVigente = 48000,
                    CategoriaId = pantalones.Id,
                    MarcaId = adidas.Id,
                    Imagen = "/images/productos/pantalon-adidas.jpg"
                },

                // BUZOS
                new Producto
                {
                    Activo = true,
                    Nombre = "Buzo Nike",
                    Descripcion = "Buzo de friza con capucha y bolsillo canguro.",
                    PrecioVigente = 68000,
                    CategoriaId = buzos.Id,
                    MarcaId = nike.Id,
                    Imagen = "/images/productos/buzo-nike.jpg"
                },

                new Producto
                {
                    Activo = true,
                    Nombre = "Buzo Puma",
                    Descripcion = "Buzo de algodón con cuello redondo.",
                    PrecioVigente = 55000,
                    CategoriaId = buzos.Id,
                    MarcaId = puma.Id,
                    Imagen = "/images/productos/buzo-puma.jpg"
                },

                // CAMPERAS
                new Producto
                {
                    Activo = true,
                    Nombre = "Campera Adidas",
                    Descripcion = "Campera rompevientos con capucha.",
                    PrecioVigente = 98000,
                    CategoriaId = camperas.Id,
                    MarcaId = adidas.Id,
                    Imagen = "/images/productos/campera-adidas.jpg"
                },

                new Producto
                {
                    Activo = true,
                    Nombre = "Campera Levi's",
                    Descripcion = "Campera de jean clásica.",
                    PrecioVigente = 120000,
                    CategoriaId = camperas.Id,
                    MarcaId = levis.Id,
                    Imagen = "/images/productos/campera-levis.jpg"
                },

                // PAUSADOS (Activo = false): en el catalogo se ven dentro de su categoria
                // con la etiqueta Pausado, al final del grupo
                // y en la ficha no se pueden agregar al carrito
                new Producto
                {
                    Activo = false,
                    Nombre = "Buzo Levi's",
                    Descripcion = "Buzo con capucha y logo clásico.",
                    PrecioVigente = 60000,
                    CategoriaId = buzos.Id,
                    MarcaId = levis.Id,
                    Imagen = "/images/productos/buzo-levis.jpg"
                },

                new Producto
                {
                    Activo = false,
                    Nombre = "Campera Puma",
                    Descripcion = "Campera inflable liviana.",
                    PrecioVigente = 89000,
                    CategoriaId = camperas.Id,
                    MarcaId = puma.Id,
                    Imagen = "/images/productos/campera-puma.jpg"
                }
            };

            // Evitar productos duplicados
            foreach (var producto in productosSeed)
            {
                bool existe = await _context.Productos
                    .AnyAsync(p => p.Nombre == producto.Nombre);

                if (!existe)
                {
                    _context.Productos.Add(producto);
                }
            }

            await _context.SaveChangesAsync();
        }


        // =====================================================
        // PRECARGA DE EMPLEADOS (contraseña: Password1!)
        // =====================================================

        private async Task CrearEmpleados()
        {
            var empleadosSeed = new[]
            {
                new Empleado
                {
                    UserName = "empleado1@ort.edu.ar",
                    Email = "empleado1@ort.edu.ar",
                    Nombre = "Martín",
                    Apellido = "Gómez",
                    DNI = "30111222",
                    Telefono = "1145551111",
                    Direccion = "Av. Rivadavia 1000",
                    FechaAlta = DateTime.Now
                },
                new Empleado
                {
                    UserName = "empleado2@ort.edu.ar",
                    Email = "empleado2@ort.edu.ar",
                    Nombre = "Lucía",
                    Apellido = "Fernández",
                    DNI = "30111223",
                    Telefono = "1145551112",
                    Direccion = "Av. Rivadavia 1050",
                    FechaAlta = DateTime.Now
                }
            };

            foreach (var empleado in empleadosSeed)
            {
                // Si ya existe, no se vuelve a crear
                if (await _userManager.FindByEmailAsync(empleado.Email) != null)
                {
                    continue;
                }

                empleado.Legajo = await GenerarLegajoAsync();

                // UserManager hashea la contraseña y completa los campos normalizados
                var resultado = await _userManager.CreateAsync(empleado, Roles.PasswordPorDefecto);

                if (!resultado.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"No se pudo crear el empleado {empleado.Email}: " +
                        string.Join(", ", resultado.Errors.Select(e => e.Description)));
                }

                await _userManager.AddToRoleAsync(empleado, Roles.Empleado);
            }
        }

        // Mismo criterio de generación de Legajo que usa EmpleadosController (EMP-0001)
        // con UNA sola consulta se trae solo el ultimo legajo, no todos:
        // el formato EMP-0001 tiene siempre el mismo largo,
        // asi que ordenado de mayor a menor como texto, el primero es el numero mas alto
        // equivale en SQL a: SELECT TOP(1) Legajo FROM Empleados ORDER BY Legajo DESC
        private async Task<string> GenerarLegajoAsync()
        {
            var ultimo = await _context.Empleados
                .OrderByDescending(e => e.Legajo)
                .Select(e => e.Legajo)
                .FirstOrDefaultAsync();

            // si todavia no hay empleados, se arranca desde 0 y el primero es EMP-0001
            int numero = 0;

            if (!string.IsNullOrEmpty(ultimo) && ultimo.StartsWith("EMP-"))
            {
                // Substring(4) saca "EMP-" y deja solo el numero, por ejemplo "0007"
                int.TryParse(ultimo.Substring(4), out numero);
            }

            // D4 completa con ceros a la izquierda hasta 4 digitos: 8 -> 0008
            return $"EMP-{(numero + 1):D4}";
        }


        // =====================================================
        // PRECARGA DE CLIENTES (contraseña: Password1!)
        // =====================================================

        private async Task CrearClientes()
        {
            var clientesSeed = new[]
            {
                new Cliente
                {
                    UserName = "cliente1@ort.edu.ar",
                    Email = "cliente1@ort.edu.ar",
                    Nombre = "Ana",
                    Apellido = "Pérez",
                    DNI = "30222333",
                    Telefono = "1145552221",
                    Direccion = "Av. Santa Fe 2000",
                    FechaAlta = DateTime.Now,
                    IdentificacionUnica = "27-30222333-4"
                },
                new Cliente
                {
                    UserName = "cliente2@ort.edu.ar",
                    Email = "cliente2@ort.edu.ar",
                    Nombre = "Diego",
                    Apellido = "Suárez",
                    DNI = "30222334",
                    Telefono = "1145552222",
                    Direccion = "Av. Santa Fe 2050",
                    FechaAlta = DateTime.Now,
                    IdentificacionUnica = "20-30222334-7"
                }
            };

            foreach (var cliente in clientesSeed)
            {
                // Si ya existe, no se vuelve a crear
                if (await _userManager.FindByEmailAsync(cliente.Email) != null)
                {
                    continue;
                }

                var resultado = await _userManager.CreateAsync(cliente, Roles.PasswordPorDefecto);

                if (!resultado.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"No se pudo crear el cliente {cliente.Email}: " +
                        string.Join(", ", resultado.Errors.Select(e => e.Description)));
                }

                await _userManager.AddToRoleAsync(cliente, Roles.Cliente);
            }

            // Los carritos activos los crea CrearCarritos(), más abajo
        }

        // =====================================================
        // PRECARGA CARRITOS
        // =====================================================

        private async Task CrearCarritos()
        {
            // Obtener todos los clientes registrados
            var clientes = await _context.Clientes.ToListAsync();

            // Recorrer cada cliente
            foreach (var cliente in clientes)
            {
                // Verificar si ya tiene un carrito activo
                bool tieneCarritoActivo = await _context.Carritos
                    .AnyAsync(c =>
                        c.ClienteId == cliente.Id &&
                        c.Activo);

                // Crear el carrito solamente si no existe
                if (!tieneCarritoActivo)
                {
                    _context.Carritos.Add(new Carrito
                    {
                        ClienteId = cliente.Id,
                        Activo = true
                    });
                }
            }

            // Guardar los carritos nuevos
            await _context.SaveChangesAsync();
        }


        // =====================================================
        // PRECARGA DE COMPRAS
        // =====================================================
        private async Task CrearCompras()
        {
            // Si ya hay compras, no se vuelve a cargar nada
            if (await _context.Compras.AnyAsync())
            {
                return;
            }

            var clientes = await _context.Clientes.OrderBy(c => c.Id).ToListAsync();
            var sucursales = await _context.Sucursales.Where(s => s.Activa).OrderBy(s => s.Id).ToListAsync();
            var productos = await _context.Productos.OrderBy(p => p.Id).ToListAsync();

            if (clientes.Count == 0 || sucursales.Count == 0 || productos.Count == 0)
            {
                throw new InvalidOperationException(
                    "Deben existir Clientes, Sucursales y Productos antes de precargar Compras.");
            }

            for (int i = 0; i < 5; i++)
            {
                var cliente = clientes[i % clientes.Count];
                var sucursal = sucursales[i % sucursales.Count];

                // Cada Compra consume su propio Carrito, que queda inactivo (relación 1 a 1)
                var carrito = new Carrito
                {
                    ClienteId = cliente.Id,
                    Activo = false,

                    // las listas de los modelos no vienen inicializadas (quedan en null).
                    // Si leo de la base y la lista está en null, me olvidé el Include, y lo arreglo poniéndolo. Si creo un objeto nuevo, la lista no existe todavía, así que la creo yo antes de usarla.
                    // por eso, aca si se crea la lista para poder agregarle los items con Add abajo y tener datos de prueba precargados
                    CarritoItems = new List<CarritoItem>()
                };

                // Hasta 2 productos distintos por carrito
                var productosDelCarrito = productos.Skip(i % productos.Count).Take(2).ToList();

                foreach (var producto in productosDelCarrito)
                {
                    carrito.CarritoItems.Add(new CarritoItem
                    {
                        Producto = producto,
                        ValorUnitario = producto.PrecioVigente, // congela el precio vigente
                        Cantidad = (i % 3) + 1
                    });
                }

                _context.Compras.Add(new Compra
                {
                    ClienteId = cliente.Id,
                    SucursalId = sucursal.Id,
                    Carrito = carrito,
                    Fecha = DateTime.Now.AddDays(-i),
                    Total = carrito.CarritoItems.Sum(ci => ci.Subtotal) // Total persistido
                });
            }

            await _context.SaveChangesAsync();
        }
    }
}