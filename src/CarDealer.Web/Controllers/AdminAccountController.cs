using System.Security.Claims;
using CarDealer.Web.Data;
using CarDealer.Web.Models;
using CarDealer.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CarDealer.Web.Controllers;

[Route("admin")]
public class AdminAccountController(AppDbContext db, IOptions<DemoOptions> demo, ILogger<AdminAccountController> logger) : Controller
{
    private static readonly PasswordHasher<AdminUser> Hasher = AdminSession.Hasher;

    // Used so a wrong email takes as long as a wrong password (doesn't reveal which emails exist).
    private static readonly AdminUser DummyUser = new() { Email = "nobody" };
    private static readonly string DummyHash = Hasher.HashPassword(DummyUser, Guid.NewGuid().ToString());

    [HttpGet("login")]
    public IActionResult Login(string? returnUrl)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction(nameof(AdminCarsController.Index), "AdminCars");
        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost("login")]
    [EnableRateLimiting("login")]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var email = model.Email.Trim().ToLowerInvariant();
        var user = await db.AdminUsers.FirstOrDefaultAsync(u => u.Email == email);

        if (user is null)
        {
            Hasher.VerifyHashedPassword(DummyUser, DummyHash, model.Password);
            return LoginFailed(model);
        }

        var result = Hasher.VerifyHashedPassword(user, user.PasswordHash, model.Password);
        if (result == PasswordVerificationResult.Failed)
            return LoginFailed(model);

        if (user.SellerId is int sellerId &&
            await db.Sellers.AnyAsync(s => s.Id == sellerId && s.Status == SellerStatus.Suspended))
        {
            ModelState.AddModelError(string.Empty, "This account has been suspended. Please contact us.");
            model.Password = "";
            return View(model);
        }

        if (result == PasswordVerificationResult.SuccessRehashNeeded)
            user.PasswordHash = Hasher.HashPassword(user, model.Password);
        user.LastLoginAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
            AdminSession.CreatePrincipal(user),
            new AuthenticationProperties { IsPersistent = model.RememberMe });

        logger.LogInformation("Admin {UserId} logged in", user.Id);

        if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            return LocalRedirect(model.ReturnUrl);
        return RedirectToAction(nameof(AdminCarsController.Index), "AdminCars");
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(HomeController.Index), "Home");
    }

    // ---------------------------------------------------------------- change password

    [Authorize]
    [HttpGet("account/password")]
    public IActionResult Password() => View(new ChangePasswordViewModel());

    [Authorize]
    [HttpPost("account/password")]
    [EnableRateLimiting("login")]
    public async Task<IActionResult> Password(ChangePasswordViewModel model)
    {
        if (demo.Value.Enabled)
        {
            TempData["Error"] = "Passwords can't be changed on the demo site.";
            return RedirectToAction(nameof(Password));
        }
        if (!ModelState.IsValid)
            return View(model);

        var user = AdminSession.UserId(User) is int id ? await db.AdminUsers.FindAsync(id) : null;
        if (user is null)
            return RedirectToAction(nameof(Login));

        if (Hasher.VerifyHashedPassword(user, user.PasswordHash, model.CurrentPassword) == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError(nameof(model.CurrentPassword), "That isn't your current password.");
            return View(new ChangePasswordViewModel());
        }
        if (model.NewPassword == model.CurrentPassword)
        {
            ModelState.AddModelError(nameof(model.NewPassword), "Choose a password you haven't used here before.");
            return View(new ChangePasswordViewModel());
        }

        AdminSession.SetPassword(user, model.NewPassword);
        await db.SaveChangesAsync();

        // Keep this browser logged in with the new stamp; every other session is signed out.
        var persistent = (await HttpContext.AuthenticateAsync()).Properties?.IsPersistent ?? false;
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
            AdminSession.CreatePrincipal(user), new AuthenticationProperties { IsPersistent = persistent });

        logger.LogInformation("Admin {UserId} changed their password", user.Id);
        TempData["Message"] = "Password changed. Any other devices logged in as you have been signed out.";
        return RedirectToAction(nameof(Password));
    }

    private IActionResult LoginFailed(LoginViewModel model)
    {
        logger.LogWarning("Failed admin login attempt");
        ModelState.AddModelError(string.Empty, "Email or password is incorrect.");
        model.Password = "";
        return View(model);
    }
}
