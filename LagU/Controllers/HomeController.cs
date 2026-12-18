using System.Diagnostics;
using LagU.Models;
using Microsoft.AspNetCore.Mvc;

namespace LagU.Controllers
{
    // Already single-responsibility: it only serves static pages, so it needs no services.
    public class HomeController : Controller
    {
        public IActionResult Index() => View();

        public IActionResult OpenToday() => View();

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error() =>
            View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        public IActionResult Terms()
        {
            return View();
        }

        public IActionResult Privacy()
        {
            return RedirectToAction(nameof(Terms), null, "privacy");
        }

        public IActionResult Guidelines()
        {
            return RedirectToAction(nameof(Terms), null, "guidelines");
        }
    }
}
