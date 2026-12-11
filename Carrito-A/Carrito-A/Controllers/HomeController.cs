using Carrito_A.ViewModels;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;


namespace Carrito_A.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }
        //Cada vez que se llama a Home/Error, genera la página de error de nuevo y no usa una copia anterior
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
