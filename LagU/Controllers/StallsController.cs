using Microsoft.AspNetCore.Mvc;

namespace LagU.Controllers
{
    public class StallsController : Controller
    {
        public IActionResult OpenToday()
        {
            return View();
        }
    }
}
