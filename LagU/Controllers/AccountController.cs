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
        //==================================================================================SETUP======================================================================================//
        private readonly AppDbContext _context;
        private readonly PasswordHasher<AppUser> _passwordHasher = new();

        public AccountController(AppDbContext context)
        {
            _context = context;
        }

        //================================================================================REGISTER=====================================================================================//
        [HttpGet]
        public IActionResult Register(string role = "Seller")
        {
            return View(new RegisterModel
            {
                Role = role == "Buyer" ? "Buyer" : "Seller"
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterModel model)
        {
            if (model.Role == "Seller" && string.IsNullOrWhiteSpace(model.StallName))
            {
                ModelState.AddModelError(nameof(model.StallName), "Stall name is required for sellers.");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var normalizedEmail = model.Email.Trim().ToLowerInvariant();
            if (await _context.AppUser.AnyAsync(s => s.Email.ToLower() == normalizedEmail))
            {
                ModelState.AddModelError(nameof(model.Email), "An account with this email already exists.");
                return View(model);
            }

            var seller = new AppUser
            {
                FullName = model.FullName.Trim(),
                Email = normalizedEmail,
                Role = model.Role == "Seller" ? "Seller" : "Buyer"
            };
            seller.PasswordHash = _passwordHasher.HashPassword(seller, model.Password);

            _context.AppUser.Add(seller);
            await _context.SaveChangesAsync();

            if (seller.Role == "Seller")
            {
                var stall = new Stall
                {
                    SellerId = seller.Id,
                    Name = model.StallName!.Trim(),
                    Category = model.PrimaryCategory ?? "Food",
                    IsOpen = false,
                    PostedAt = DateTime.Now
                };
                _context.Stalls.Add(stall);
                await _context.SaveChangesAsync();
            }

            await SignInUserAsync(seller, rememberMe: true);

            return seller.Role == "Seller"
                ? RedirectToAction("Start", "Sellers")
                : RedirectToAction("OpenToday", "Stalls");
        }

        //==================================================================================LOGIN======================================================================================//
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

            var identifier = model.Identifier.Trim();
            var normalizedEmail = identifier.ToLowerInvariant();

            // Match by FullName or Email
            var user = await _context.AppUser
                .FirstOrDefaultAsync(u => u.FullName == identifier || u.Email.ToLower() == normalizedEmail);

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

        //=================================================================================LOGOUT=====================================================================================//
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Index", "Home");
        }

        //=================================================================================HELPERS====================================================================================//
        private async Task SignInUserAsync(AppUser user, bool rememberMe)
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.FullName),
                new Claim(ClaimTypes.Email, user.Email ?? ""),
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