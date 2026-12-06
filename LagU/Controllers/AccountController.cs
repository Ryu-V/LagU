using Microsoft.AspNetCore.Mvc;
using LagU.Models;
namespace LagU.Controllers
{
    public class AccountController : Controller
    {
        //Login
        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            return View(new LoginModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Login(LoginModel model, string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // TODO: Authenticate user credentials against your database/Identity
            // bool isValid = _authService.ValidateUser(model.Identifier, model.Password);
            // if (!isValid)
            // {
            //     ModelState.AddModelError(string.Empty, "Invalid login credentials.");
            //     return View(model);
            // }

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction("Index", "Home");
        }

        //Register
        public IActionResult Register()
        {
            return View(new RegisterModel());
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Register(RegisterModel model)
        {
            if (model.Role == "Seller" && string.IsNullOrWhiteSpace(model.StallName))
            {
                ModelState.AddModelError(nameof(model.StallName), "Stall name is required for sellers.");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // TODO: Save user and stall to database, sign in user
            if (model.Role == "Seller")
            {
                return RedirectToAction("StallSetup", "Seller");
            }

            return RedirectToAction("Index", "Home");
        }
    }
}
