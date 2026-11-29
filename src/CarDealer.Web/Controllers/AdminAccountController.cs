using System.Security.Claims;
using CarDealer.Web.Data;
using CarDealer.Web.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace CarDealer.Web.Controllers;

[Route("admin")]
public class AdminAccountController(AppDbContext db, ILogger<AdminAccountController> logger) : Controller
{
    private static readonly PasswordHasher<AdminUser> Hasher = new();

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

        if (result == PasswordVerificationResult.SuccessRehashNeeded)
            user.PasswordHash = Hasher.HashPassword(user, model.Password);
        user.LastLoginAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Email),
            new(ClaimTypes.Role, "Admin"),
        };
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity),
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

    private IActionResult LoginFailed(LoginViewModel model)
    {
        logger.LogWarning("Failed admin login attempt");
        ModelState.AddModelError(string.Empty, "Email or password is incorrect.");
        model.Password = "";
        return View(model);
    }
}
