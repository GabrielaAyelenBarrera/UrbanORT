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
    public class MarcasController : Controller
    {
        private readonly MiDbContext _context;

        public MarcasController(MiDbContext context)
        {
            _context = context;
        }

        // GET: Marcas
        // buscar: texto a buscar en el nombre o la descripción
        public async Task<IActionResult> Index(string buscar)
        {
            var marcas = _context.Marcas.AsQueryable();

            if (!string.IsNullOrWhiteSpace(buscar))
            {
                buscar = buscar.Trim();

                marcas = marcas.Where(m =>
                    m.Nombre.Contains(buscar) ||
                    m.Descripcion.Contains(buscar));
            }

            ViewData["Buscar"] = buscar;

            return View(await marcas.OrderBy(m => m.Nombre).ToListAsync());
        }

        // GET: Marcas/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var marca = await _context.Marcas
                .FirstOrDefaultAsync(m => m.Id == id);
            if (marca == null)
            {
                return NotFound();
            }

            return View(marca);
        }

        // GET: Marcas/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: Marcas/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Id,Nombre,Descripcion")] Marca marca)
        {
            if (await NombreRepetido(marca))
            {
                ModelState.AddModelError(nameof(Marca.Nombre), "Ya existe una marca con ese nombre.");
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Add(marca);
                    await _context.SaveChangesAsync();

                    TempData["Mensaje"] = "La marca se creó correctamente.";
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateException ex) when (ErroresBd.EsClaveDuplicada(ex))
                {
                    // Otro empleado creó el mismo nombre justo en este momento
                    ModelState.AddModelError(nameof(Marca.Nombre), "Ya existe una marca con ese nombre.");
                }
            }

            return View(marca);
        }

        // GET: Marcas/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var marca = await _context.Marcas.FindAsync(id);
            if (marca == null)
            {
                return NotFound();
            }
            return View(marca);
        }

        // POST: Marcas/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Nombre,Descripcion")] Marca marca)
        {
            if (id != marca.Id)
            {
                return NotFound();
            }

            if (await NombreRepetido(marca))
            {
                ModelState.AddModelError(nameof(Marca.Nombre), "Ya existe una marca con ese nombre.");
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(marca);
                    await _context.SaveChangesAsync();

                    TempData["Mensaje"] = "La marca se actualizó correctamente.";
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!MarcaExists(marca.Id))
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
                    ModelState.AddModelError(nameof(Marca.Nombre), "Ya existe una marca con ese nombre.");
                }
            }

            return View(marca);
        }

        // Sin Delete: las marcas no pueden eliminarse (enunciado).

        private bool MarcaExists(int id)
        {
            return _context.Marcas.Any(e => e.Id == id);
        }

        private async Task<bool> NombreRepetido(Marca marca)
        {
            return await _context.Marcas
                .AnyAsync(m => m.Nombre == marca.Nombre && m.Id != marca.Id);
        }
    }
}