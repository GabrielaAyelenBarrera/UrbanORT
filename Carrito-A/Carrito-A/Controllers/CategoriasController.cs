using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Carrito_A.Data;
using Carrito_A.Helpers;
using Carrito_A.Models;

namespace Carrito_A.Controllers
{
    [Authorize(Roles = Roles.Empleado)]
    public class CategoriasController : Controller
    {
        private readonly MiDbContext _context;

        public CategoriasController(MiDbContext context)
        {
            _context = context;
        }

        // GET: Categorias
        // buscar: texto a buscar en el nombre o la descripción
        public async Task<IActionResult> Index(string buscar)
        {
            var categorias = _context.Categorias.AsQueryable();

            if (!string.IsNullOrWhiteSpace(buscar))
            {
                buscar = buscar.Trim();

                categorias = categorias.Where(c =>
                    c.Nombre.Contains(buscar) ||
                    c.Descripcion.Contains(buscar));
            }

            ViewData["Buscar"] = buscar;

            return View(await categorias.OrderBy(c => c.Nombre).ToListAsync());
        }

        // GET: Categorias/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var categoria = await _context.Categorias
                .FirstOrDefaultAsync(m => m.Id == id);
            if (categoria == null)
            {
                return NotFound();
            }

            return View(categoria);
        }

        // GET: Categorias/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: Categorias/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Id,Nombre,Descripcion")] Categoria categoria)
        {
            if (await NombreRepetido(categoria))
            {
                ModelState.AddModelError(nameof(Categoria.Nombre), "Ya existe una categoría con ese nombre.");
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Add(categoria);
                    await _context.SaveChangesAsync();

                    TempData["Mensaje"] = "La categoría se creó correctamente.";
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateException ex) when (ErroresBd.EsClaveDuplicada(ex))
                {
                    // Otro empleado creó el mismo nombre justo en este momento
                    ModelState.AddModelError(nameof(Categoria.Nombre), "Ya existe una categoría con ese nombre.");
                }
            }

            return View(categoria);
        }

        // GET: Categorias/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var categoria = await _context.Categorias.FindAsync(id);
            if (categoria == null)
            {
                return NotFound();
            }
            return View(categoria);
        }

        // POST: Categorias/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Nombre,Descripcion")] Categoria categoria)
        {
            if (id != categoria.Id)
            {
                return NotFound();
            }

            if (await NombreRepetido(categoria))
            {
                ModelState.AddModelError(nameof(Categoria.Nombre), "Ya existe una categoría con ese nombre.");
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(categoria);
                    await _context.SaveChangesAsync();

                    TempData["Mensaje"] = "La categoría se actualizó correctamente.";
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!CategoriaExists(categoria.Id))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                catch (DbUpdateException ex) when (ErroresBd.EsClaveDuplicada(ex))
                {
                    ModelState.AddModelError(nameof(Categoria.Nombre), "Ya existe una categoría con ese nombre.");
                }
            }

            return View(categoria);
        }

        // Sin Delete: las categorías no pueden eliminarse (enunciado).

        private bool CategoriaExists(int id)
        {
            return _context.Categorias.Any(e => e.Id == id);
        }

        private async Task<bool> NombreRepetido(Categoria categoria)
        {
            return await _context.Categorias
                .AnyAsync(c => c.Nombre == categoria.Nombre && c.Id != categoria.Id);
        }
    }
}