using LagU.Models;
using LagU.Services.Abstractions;
using Microsoft.AspNetCore.Mvc;

namespace LagU.Controllers
{
    public class AccountController : Controller
    {
        private readonly IAccountService _accounts;
        private readonly IAuthSession _session;
        private readonly IPasswordResetService _passwordReset;

        public AccountController(IAccountService accounts, IAuthSession session, IPasswordResetService passwordReset)
        {
            _accounts = accounts;
            _session = session;
            _passwordReset = passwordReset;
        }

        //================================================================================REGISTER=====================================================================================//
        [HttpGet]
        public IActionResult Register(string role = "Seller")
        {
            return View(new RegisterModel { Role = role == "Buyer" ? "Buyer" : "Seller" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var result = await _accounts.RegisterAsync(model);
            if (!result.Succeeded)
            {
                ModelState.AddModelError(result.ErrorField ?? string.Empty, result.Error!);
                return View(model);
            }

            await _session.SignInAsync(result.Value!, persistent: true);

            return result.Value!.Role == "Seller"
                ? RedirectToAction("MyStall", "Sellers")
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
            if (!ModelState.IsValid) return View(model);

            var result = await _accounts.AuthenticateAsync(model);
            if (!result.Succeeded)
            {
                ModelState.AddModelError(result.ErrorField ?? string.Empty, result.Error!);
                return View(model);
            }

            await _session.SignInAsync(result.Value!, model.RememberMe);

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            return RedirectToHome(result.Value!);
        }

        //=================================================================================LOGOUT=====================================================================================//
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _session.SignOutAsync();
            return RedirectToAction("Index", "Home");
        }

        //=============================================================================FORGOT PASSWORD================================================================================//
        [HttpGet]
        public IActionResult ForgotPassword() => View(new ForgotPasswordModel());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordModel model)
        {
            if (!ModelState.IsValid) return View(model);

            await _passwordReset.RequestResetAsync(model.Email, token =>
                Url.Action("ResetPassword", "Account", new { token }, Request.Scheme)!);

            // Same response whether or not the email exists.
            return RedirectToAction(nameof(ForgotPasswordConfirmation));
        }

        [HttpGet]
        public IActionResult ForgotPasswordConfirmation() => View();

        //==============================================================================RESET PASSWORD================================================================================//
        [HttpGet]
        public async Task<IActionResult> ResetPassword(string? token)
        {
            if (string.IsNullOrWhiteSpace(token) || !await _passwordReset.IsTokenValidAsync(token))
                return View("ResetPasswordInvalid");

            return View(new ResetPasswordModel { Token = token });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(ResetPasswordModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var result = await _passwordReset.ResetPasswordAsync(model.Token, model.Password);
            if (!result.Succeeded)
                return View("ResetPasswordInvalid");

            return RedirectToAction(nameof(ResetPasswordConfirmation));
        }

        [HttpGet]
        public IActionResult ResetPasswordConfirmation() => View();

        private IActionResult RedirectToHome(AppUser user) =>
            user.Role == "Seller"
            ? RedirectToAction("MyStall", "Sellers")
            : RedirectToAction("OpenToday", "Stalls");
    }
}