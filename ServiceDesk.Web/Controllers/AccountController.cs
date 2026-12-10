using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using ServiceDesk.Core.Constants;
using ServiceDesk.Infrastructure.Identity;
using ServiceDesk.Web.ViewModels.Account;

namespace ServiceDesk.Web.Controllers { 

/// <summary>
/// Handles user sign-in, one-click demo logins (Development only),
/// sign-out, and the Access Denied page.
/// </summary>
    public class AccountController(
        SignInManager<ApplicationUser> signInManager,
        UserManager<ApplicationUser> userManager,
        IWebHostEnvironment environment) : Controller
    {
        // Shows the login page
        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login(string? returnUrl = null)
        {
            // If the user is already signed in, send them straight to the home page
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Index", "Home");
            }

            ViewBag.ShowDemoLogins = environment.IsDevelopment();

            return View(new LoginViewModel { ReturnUrl = returnUrl });
        }

        // Handles standard email and password sign-in
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            ViewBag.ShowDemoLogins = environment.IsDevelopment();

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await userManager.FindByEmailAsync(model.Email);

            if (user is null)
            {
                ModelState.AddModelError(string.Empty, "Invalid email or password.");
                return View(model);
            }

            // Prevent deactivated employees or agents from signing in
            if (!user.IsActive)
            {
                ModelState.AddModelError(string.Empty, "Your account is inactive. Please contact an IT administrator.");
                return View(model);
            }

            var signInResult = await signInManager.PasswordSignInAsync(
                user,
                model.Password,
                model.RememberMe,
                lockoutOnFailure: true);

            if (signInResult.Succeeded)
            {
                TempData["Success"] = $"Welcome back, {user.FullName}!";
                return RedirectToSafeUrl(model.ReturnUrl);
            }

            if (signInResult.IsLockedOut)
            {
                ModelState.AddModelError(string.Empty, "Too many failed attempts. Please wait a few minutes and try again.");
                return View(model);
            }

            ModelState.AddModelError(string.Empty, "Invalid email or password.");
            return View(model);
        }

        // Signs in one of the seeded demo accounts in a single click (enabled only in Development)
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DemoLogin(string role, string? returnUrl = null)
        {
            if (!environment.IsDevelopment())
            {
                return NotFound();
            }

            // Match the requested role to the demo emails created by DbSeeder
            var demoEmail = role switch
            {
                AppRoles.Admin => "admin@servicedesk.local",
                AppRoles.Agent => "agent@servicedesk.local",
                AppRoles.Employee => "employee@servicedesk.local",
                _ => null
            };

            if (demoEmail is null)
            {
                return BadRequest("Unknown demo role.");
            }

            var user = await userManager.FindByEmailAsync(demoEmail);

            if (user is null || !user.IsActive)
            {
                TempData["Error"] = "Demo account not found. Make sure DbSeeder has run.";
                return RedirectToAction(nameof(Login));
            }

            await signInManager.SignInAsync(user, isPersistent: false);

            TempData["Success"] = $"Signed in as demo {role} ({user.FullName}).";
            return RedirectToSafeUrl(returnUrl);
        }

        // Signs the current user out and clears their login cookie
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await signInManager.SignOutAsync();
            TempData["Info"] = "You have been signed out.";
            return RedirectToAction(nameof(Login));
        }

        // Shown when a signed-in user tries to open a page their role cannot access
        [HttpGet]
        [AllowAnonymous]
        public IActionResult AccessDenied()
        {
            return View();
        }

        // Only redirect to ReturnUrl if it points to a local page inside our own app
        private IActionResult RedirectToSafeUrl(string? returnUrl)
        {
            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return LocalRedirect(returnUrl);
            }

            return RedirectToAction("Index", "Home");
        }
    }
}