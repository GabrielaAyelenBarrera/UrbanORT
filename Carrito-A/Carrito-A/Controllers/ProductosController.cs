
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Carrito_A.Models;
using Carrito_A.Data;
using System.Threading.Tasks;
using System.Linq;
using Microsoft.AspNetCore.Mvc.Rendering;
using Carrito_A.Models.ViewModels;
using Carrito_A.Helpers;
// IWebHostEnvironment: para saber donde esta la carpeta wwwroot
using Microsoft.AspNetCore.Hosting;
// IFormFile: el archivo de la imagen que sube el empleado
using Microsoft.AspNetCore.Http;
using System;
// Path, Directory y FileStream: para guardar el archivo en el disco
using System.IO;

public class ProductosController : Controller
{
    private readonly MiDbContext _context;

    // se usa para obtener la ruta de wwwroot, donde se guardan las imagenes
    // Permite acceder a los datos del ambiente de trabajo
    private readonly IWebHostEnvironment _environment;

    // peso maximo de la imagen: 2 MB, expresado en bytes (1 MB = 1024 * 1024 bytes)
    private const long TamanioMaximoImagen = 2 * 1024 * 1024;

    // extensiones de imagen que se aceptan
    private static readonly string[] ExtensionesPermitidas = { ".jpg", ".jpeg", ".png", ".webp" };

    public ProductosController(MiDbContext context, IWebHostEnvironment environment)
    {
        _context = context;
        _environment = environment;
    }

    // GET: PRODUCTOS
    // Acceso público: Visitantes, Clientes y Empleados
    // es el catalogo de la tienda, la vista muestra los productos en tarjetas (cards)
    // recibe los filtros que elige el cliente: categoria, marca y orden
    // todos son opcionales, si no vienen se muestran todos los productos ordenados por nombre
    public async Task<IActionResult> Index(int? categoriaId, int? marcaId, string orden = "nombre")
    {
        // consulta base: productos con su categoria y su marca
        // todavia no se ejecuta, se va armando y se ejecuta recien en el ToListAsync
        // se usa IQueryable porque los filtros y el orden se agregan con if segun lo que elija el cliente,
        // y la misma consulta se reusa para contar los productos de los chips sin repetir el filtro de marca
        // no se usa var porque tomaria el tipo del Include y despues consulta = consulta.Where(...) no compila
        IQueryable<Producto> consulta = _context.Productos
           .Include(p => p.Categoria)
           .Include(p => p.Marca);

        // filtro por marca, si se eligio una
        if (marcaId != null)
        {
            consulta = consulta.Where(p => p.MarcaId == marcaId);
        }

        // cantidad de productos por categoria para los chips, ej: Remeras (3)
        // se cuenta despues de filtrar por marca y antes de filtrar por categoria,
        // asi cada chip muestra cuantos productos va a ver el cliente si lo elige
        var cantidadPorCategoria = await consulta
            .GroupBy(p => p.CategoriaId)
            .Select(g => new { CategoriaId = g.Key, Cantidad = g.Count() })
            .ToDictionaryAsync(x => x.CategoriaId, x => x.Cantidad);

        //se filtran los productos por categoria si se pasa un parametro categoriaId, de lo contrario se muestran todos los productos
        if (categoriaId != null)
        {
            consulta = consulta.Where(p => p.CategoriaId == categoriaId);
        }

        // orden: siempre primero los activos y despues los pausados,
        // y dentro de cada grupo segun lo que eligio el cliente
        if (orden == "precio-asc")
        {
            consulta = consulta
                .OrderByDescending(p => p.Activo)
                .ThenBy(p => p.PrecioVigente);
        }
        else if (orden == "precio-desc")
        {
            consulta = consulta
                .OrderByDescending(p => p.Activo)
                .ThenByDescending(p => p.PrecioVigente);
        }
        else
        {
            // cualquier otro valor se toma como orden por nombre
            orden = "nombre";

            consulta = consulta
                .OrderByDescending(p => p.Activo)
                .ThenBy(p => p.Nombre);
        }

        // se arma el ViewModel con todo lo que necesita la vista
        var catalogo = new CatalogoViewModel
        {
            Productos = await consulta.ToListAsync(),

            Categorias = await _context.Categorias
                .OrderBy(c => c.Nombre)
                .ToListAsync(),

            CantidadPorCategoria = cantidadPorCategoria,

            Marcas = new SelectList(
                await _context.Marcas.OrderBy(m => m.Nombre).ToListAsync(),
                "Id",
                "Nombre",
                marcaId),

            CategoriaId = categoriaId,
            MarcaId = marcaId,
            Orden = orden
        };

        return View(catalogo);
    }

    // GET: PRODUCTOS/Gestion
    // Solo Empleado
    // listado de gestion del empleado: tabla con estado, editar, habilitar y deshabilitar
    // se separa del catalogo para que el cliente no vea datos internos como el estado
    [Authorize(Roles = "Empleado")]
    public async Task<IActionResult> Gestion(int? categoriaId)
    {
        var productos = await _context.Productos
           .Include(p => p.Categoria)
           .Include(p => p.Marca)
           // mismo filtro por categoria que el catalogo
           .Where(p => categoriaId == null || p.CategoriaId == categoriaId)
           .OrderBy(p => p.Nombre)
           .ToListAsync();

        ViewData["CategoriaId"] = new SelectList(
            _context.Categorias,
            "Id",
            "Nombre",
            categoriaId);

        return View(productos);
    }


    // GET: PRODUCTOS/Details/5
    // Acceso público
    // es la ficha del producto: imagen grande, datos, cantidad y agregar al carrito,
    // disponibilidad por sucursal y productos relacionados
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var producto = await _context.Productos
            .Include(p => p.Categoria)
            .Include(p => p.Marca)
            .FirstOrDefaultAsync(m => m.Id == id);

        if (producto == null)
        {
            return NotFound();
        }

        var detalle = new ProductoDetalleViewModel
        {
            // Propiedad = variable, se asigna el producto que se obtuvo de la base
            // O sea: el producto que se trajo de la base se guarda adentro del ViewModel
            Producto = producto,

            // solo las sucursales activas, las dadas de baja no se muestran
            Sucursales = await _context.Sucursales
                .Where(s => s.Activa)
                .OrderBy(s => s.Nombre)
                .ToListAsync(),

            // Id de las sucursales donde hay al menos 1 unidad de este producto
            SucursalesConStock = await _context.StockItems
                .Where(s => s.ProductoId == producto.Id && s.Cantidad > 0)
                .Select(s => s.SucursalId)
                .ToListAsync(),

            // relacionados: activos, de la misma categoria o de la misma marca, sin el producto actual
            // primero los de la misma categoria y se muestran hasta 4 (sigue el row-cols-md-4 de la vista, 4 por fila)
            Relacionados = await _context.Productos
                .Include(p => p.Marca)
                .Where(p => p.Id != producto.Id &&
                            p.Activo &&
                            (p.CategoriaId == producto.CategoriaId || p.MarcaId == producto.MarcaId))
                .OrderByDescending(p => p.CategoriaId == producto.CategoriaId)
                .ThenBy(p => p.Nombre)
                .Take(4)
                .ToListAsync()
        };

        return View(detalle);
    }

    // GET: PRODUCTOS/Create
    // Solo Empleado
    [Authorize(Roles = "Empleado")]
    public IActionResult Create()
    {
        ViewData["CategoriaId"] = new SelectList(
            _context.Categorias, "Id", "Nombre");

        ViewData["MarcaId"] = new SelectList(
            _context.Marcas, "Id", "Nombre");

        // producto nuevo: no hay datos para mostrar, no se manda modelo
        // asi el formulario sale con todos los campos en blanco (con new ProductoViewModel() el precio saldria en 0,00)
        return View();

    }

    // POST: PRODUCTOS/Create
    // Solo Empleado
    // recibe un ProductoViewModel porque el formulario trae el archivo de la imagen (ImagenArchivo)
    [Authorize(Roles = "Empleado")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("Nombre,Descripcion,PrecioVigente,CategoriaId,MarcaId,ImagenArchivo")]
    ProductoViewModel productoVm)
    {
        // mensaje de error al usuario si el nombre del producto ya existe en la base de datos
        if (await _context.Productos.AnyAsync(
            p => p.Nombre == productoVm.Nombre))
        {
            ModelState.AddModelError(
                nameof(ProductoViewModel.Nombre),
                "Ya existe un producto con ese nombre.");
        }

        // si el empleado eligio una imagen, se revisa que sea valida
        if (productoVm.ImagenArchivo != null)
        {
            ValidarImagen(productoVm.ImagenArchivo);
        }

        if (ModelState.IsValid)
        {
            // si no se subio imagen, queda la imagen por defecto
            string rutaImagen = "/images/productos/sin-imagen.png";

            if (productoVm.ImagenArchivo != null)
            {
                rutaImagen = await GuardarImagenAsync(productoVm.ImagenArchivo);
            }

            // se arma el Producto con los datos del ViewModel
            // a la base va la ruta de la imagen, no el archivo
            var producto = new Producto
            {
                Nombre = productoVm.Nombre,
                Descripcion = productoVm.Descripcion,
                PrecioVigente = productoVm.PrecioVigente,
                CategoriaId = productoVm.CategoriaId,
                MarcaId = productoVm.MarcaId,
                Imagen = rutaImagen
            };

            // try/catch por el indice unico de Nombre en la base:
            // el AnyAsync de arriba controla antes de guardar, pero si dos empleados
            // guardan el mismo nombre al mismo tiempo, los dos pasan ese control
            // y la base rechaza el segundo con un error de clave duplicada
            try
            {
                _context.Add(producto);
                await _context.SaveChangesAsync();

                // vuelve al listado de gestion del empleado
                return RedirectToAction(nameof(Gestion));
            }
            catch (DbUpdateException ex) when (ErroresBd.EsClaveDuplicada(ex))
            {
                // ErroresBd es el helper del proyecto que revisa la InnerException de SQL
                // en vez de mostrar la pantalla de error, se avisa en el formulario
                ModelState.AddModelError(
                    nameof(ProductoViewModel.Nombre),
                    "Ya existe un producto con ese nombre.");
            }
        }

        ViewData["CategoriaId"] = new SelectList(
            _context.Categorias, "Id", "Nombre", productoVm.CategoriaId);

        ViewData["MarcaId"] = new SelectList(
            _context.Marcas, "Id", "Nombre", productoVm.MarcaId);

        // si hay errores vuelve el formulario con los datos que cargo el empleado
        // la imagen hay que elegirla de nuevo: por seguridad, el navegador no deja (es un comportamiento fijo del navegador)
        // que la pagina complete el campo de archivo, solo lo puede elegir el usuario
        return View(productoVm);
    }

    // GET: PRODUCTOS/Edit/5
    // Solo Empleado
    [Authorize(Roles = "Empleado")]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var producto = await _context.Productos.FindAsync(id);

        if (producto == null)
        {
            return NotFound();
        }

        // se pasan los datos del producto al ViewModel del formulario
        var productoVm = new ProductoViewModel
        {
            Id = producto.Id,
            Nombre = producto.Nombre,
            Descripcion = producto.Descripcion,
            PrecioVigente = producto.PrecioVigente,
            CategoriaId = producto.CategoriaId,
            MarcaId = producto.MarcaId,
            // para mostrar la foto actual en el formulario
            ImagenActual = producto.Imagen
        };

        ViewData["CategoriaId"] = new SelectList(
            _context.Categorias, "Id", "Nombre", producto.CategoriaId);

        ViewData["MarcaId"] = new SelectList(
            _context.Marcas, "Id", "Nombre", producto.MarcaId);

        return View(productoVm);
    }

    // POST: PRODUCTOS/Edit/5
    // Solo Empleado
    [Authorize(Roles = "Empleado")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id,
        [Bind("Id,Nombre,Descripcion,PrecioVigente,CategoriaId,MarcaId,ImagenArchivo")]
        ProductoViewModel productoVm)
    {
        if (id != productoVm.Id)
        {
            return NotFound();
        }

        var productoEnBase = await _context.Productos.FindAsync(id);

        if (productoEnBase == null)
        {
            return NotFound();
        }
        // mensaje de error al usuario si el nombre del producto ya existe en la base y no es el mismo producto que se esta editando
        if (await _context.Productos.AnyAsync(
            p => p.Nombre == productoVm.Nombre &&
                 p.Id != productoVm.Id))
        {
            ModelState.AddModelError(
                nameof(ProductoViewModel.Nombre),
                "Ya existe un producto con ese nombre");
        }

        // si el empleado eligio una imagen nueva, se revisa que sea valida
        if (productoVm.ImagenArchivo != null)
        {
            ValidarImagen(productoVm.ImagenArchivo);
        }

        // permite el cambio solo de los campos que se pueden editar, para el estado del producto se usa Habilitar o Deshabilitar
        if (ModelState.IsValid)
        {
            productoEnBase.Nombre = productoVm.Nombre;
            productoEnBase.Descripcion = productoVm.Descripcion;
            productoEnBase.PrecioVigente = productoVm.PrecioVigente;
            productoEnBase.CategoriaId = productoVm.CategoriaId;
            productoEnBase.MarcaId = productoVm.MarcaId;

            // la imagen solo cambia si se subio una nueva
            // si no, el producto se queda con la que ya tenia
            if (productoVm.ImagenArchivo != null)
            {
                productoEnBase.Imagen = await GuardarImagenAsync(productoVm.ImagenArchivo);
            }

            // mismo try/catch que en Create, por el indice unico de Nombre
            try
            {
                await _context.SaveChangesAsync();

                // vuelve al listado de gestion del empleado
                return RedirectToAction(nameof(Gestion));
            }
            catch (DbUpdateException ex) when (ErroresBd.EsClaveDuplicada(ex))
            {
                ModelState.AddModelError(
                    nameof(ProductoViewModel.Nombre),
                    "Ya existe un producto con ese nombre");
            }
        }

        ViewData["CategoriaId"] = new SelectList(
            _context.Categorias, "Id", "Nombre", productoVm.CategoriaId);

        ViewData["MarcaId"] = new SelectList(
            _context.Marcas, "Id", "Nombre", productoVm.MarcaId);

        // la foto actual no viaja en el formulario, se vuelve a tomar de la base
        // para que el empleado la siga viendo si hay errores
        productoVm.ImagenActual = productoEnBase.Imagen;

        return View(productoVm);
    }

    // ==========================================
    // IMAGENES DE PRODUCTOS
    // ==========================================

    // revisa que el archivo sea una imagen y que no pese mas de 2 MB
    // si algo esta mal, agrega el error al ModelState y el formulario lo muestra debajo del campo
    private void ValidarImagen(IFormFile archivo)
    {
        // extension del archivo en minuscula, por ejemplo ".jpg"
        string extension = Path.GetExtension(archivo.FileName).ToLower();

        if (!ExtensionesPermitidas.Contains(extension))
        {
            ModelState.AddModelError(
                nameof(ProductoViewModel.ImagenArchivo),
                "La imagen tiene que ser .jpg, .jpeg, .png o .webp.");
        }

        // Length es el peso del archivo en bytes
        if (archivo.Length > TamanioMaximoImagen)
        {
            ModelState.AddModelError(
                nameof(ProductoViewModel.ImagenArchivo),
                "La imagen no puede pesar más de 2 MB.");
        }
    }

    // guarda el archivo en wwwroot/images/productos y devuelve la ruta para guardar en Producto.Imagen
    private async Task<string> GuardarImagenAsync(IFormFile archivo)
    {
        string extension = Path.GetExtension(archivo.FileName).ToLower();

        // nombre unico con Guid, asi dos imagenes con el mismo nombre no se pisan
        // y el nombre no trae espacios ni caracteres raros
        string nombreArchivo = Guid.NewGuid().ToString() + extension;

        // carpeta fisica: ...\wwwroot\images\productos
        // CreateDirectory no hace nada si la carpeta ya existe
        string carpeta = Path.Combine(_environment.WebRootPath, "images", "productos");
        Directory.CreateDirectory(carpeta);

        string rutaCompleta = Path.Combine(carpeta, nombreArchivo);

        // se copia el archivo subido al disco
        // el using cierra el archivo al terminar
        using (var stream = new FileStream(rutaCompleta, FileMode.Create))
        {
            await archivo.CopyToAsync(stream);
        }

        // ruta que usa la etiqueta img, la misma forma que las imagenes de la precarga
        return "/images/productos/" + nombreArchivo;
    }


    // saco el Delete porque no se requiere que se borren productos, solo deshabilitarlos o habilitarlos
    // Esto es para mantener la integridad de los datos, ya que un producto puede estar asociado a compras pasadas y no queremos perder esa información
    // POST: PRODUCTOS/Deshabilitar/5
    [Authorize(Roles = "Empleado")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Deshabilitar(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var producto = await _context.Productos.FindAsync(id);

        if (producto == null)
        {
            return NotFound();
        }

        producto.Activo = false;

        await _context.SaveChangesAsync();

        // vuelve al listado de gestion del empleado
        return RedirectToAction(nameof(Gestion));
    }

    // POST: PRODUCTOS/Habilitar/5
    [Authorize(Roles = "Empleado")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Habilitar(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var producto = await _context.Productos.FindAsync(id);

        if (producto == null)
        {
            return NotFound();
        }

        producto.Activo = true;

        await _context.SaveChangesAsync();

        // vuelve al listado de gestion del empleado
        return RedirectToAction(nameof(Gestion));
    }
}