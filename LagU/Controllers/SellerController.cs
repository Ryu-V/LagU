using Microsoft.AspNetCore.Mvc;

namespace LagU.Controllers
{
    public class SellersController : Controller
    {
        [HttpGet]
        public IActionResult Start()
        {
            // Not logged in -> go to login, and come back here afterwards
            if (User.Identity == null || !User.Identity.IsAuthenticated)
            {
                return RedirectToAction("Login", "Account",
                    new { returnUrl = Url.Action("Start", "Sellers") });
            }

            // Logged in -> show seller/start view
            return View();
        }
    }
}