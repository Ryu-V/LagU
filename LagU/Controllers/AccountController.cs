using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using LagU.Data;
using LagU.Models;

namespace LagU.Controllers
{
    public class AccountController : Controller
    {
        private readonly AppDbContext _context;
        private readonly PasswordHasher<Seller> _passwordHasher = new();

        public AccountController(AppDbContext context)
        {
            _context = context;
        }

        //===================================================================================LOGIN
        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            return View(new LoginModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginModel model, string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Match by FullName or Email
            var user = await _context.Sellers
                .FirstOrDefaultAsync(u => u.FullName == model.Identifier || u.Email == model.Identifier);

            if (user == null)
            {
                ModelState.AddModelError(string.Empty, "Account not found. Please check your name/email or register.");
                return View(model);
            }

            var verifyResult = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, model.Password);
            if (verifyResult == PasswordVerificationResult.Failed)
            {
                ModelState.AddModelError(string.Empty, "Invalid password.");
                return View(model);
            }

            await SignInUserAsync(user, model.RememberMe);

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return user.Role == "Seller"
                ? RedirectToAction("Start", "Sellers")
                : RedirectToAction("OpenToday", "Stalls");
        }

        //===================================================================================REGISTER
        [HttpGet]
        public IActionResult Register()
        {
            return View(new RegisterModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterModel model)
        {
            if (model.Role == "Seller" && string.IsNullOrWhiteSpace(model.StallName))
            {
                ModelState.AddModelError(nameof(model.StallName), "Stall name is required for sellers.");
            }

            bool exists = await _context.Sellers.AnyAsync(u => u.FullName == model.FullName);
            if (exists)
            {
                ModelState.AddModelError(nameof(model.FullName), "An account with this full name already exists.");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            //===================================================================================USER CREATION
            var user = new Seller
            {
                FullName = model.FullName.Trim(),
                Role = model.Role
            };
            user.PasswordHash = _passwordHasher.HashPassword(user, model.Password);

            _context.Sellers.Add(user);
            await _context.SaveChangesAsync();

            // 2. If Seller, create their initial Stall linked to their SellerId
            if (model.Role == "Seller")
            {
                var stall = new Stall
                {
                    SellerId = user.Id,
                    Name = model.StallName!.Trim(),
                    Category = model.PrimaryCategory ?? "Food",
                    IsOpen = false
                };

                _context.Stalls.Add(stall);
                await _context.SaveChangesAsync();

                // Sign them in immediately so SellersController.Start() sees them as authenticated
                await SignInUserAsync(user, rememberMe: true);
                return RedirectToAction("Start", "Sellers");
            }

            await SignInUserAsync(user, rememberMe: true);
            return RedirectToAction("OpenToday", "Stalls");
        }
        //===================================================================================LOGOUT
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Index", "Home");
        }

        private async Task SignInUserAsync(Seller user, bool rememberMe)
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.FullName),
                new Claim(ClaimTypes.Role, user.Role)
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                principal,
                new AuthenticationProperties { IsPersistent = rememberMe });
        }
    }
}