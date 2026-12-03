using CarDealer.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace CarDealer.Web.Controllers;

/// <summary>
/// Admin sign out and "Change password". Signing in itself is the Identity login page
/// (/Identity/Account/Login); /admin/login stays as a short address for it.
/// </summary>
[Route("admin")]
public class AdminAccountController(
    UserManager<ApplicationUser> users,
    SignInManager<ApplicationUser> signIn,
    IOptions<DemoOptions> demo,
    ILogger<AdminAccountController> logger) : Controller
{
    // GET /admin/login  ->  the Identity login page, coming back to the admin.
    [HttpGet("login")]
    public IActionResult Login(string? returnUrl) =>
        Redirect("/Identity/Account/Login?ReturnUrl=" + Uri.EscapeDataString(Url.IsLocalUrl(returnUrl) ? returnUrl! : "/admin"));

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await signIn.SignOutAsync();
        return RedirectToAction(nameof(HomeController.Index), "Home");
    }

    // ---------------------------------------------------------------- change password

    [Authorize(Roles = AppRoles.AdminOrStaff)]
    [HttpGet("account/password")]
    public IActionResult Password() => View(new ChangePasswordViewModel());

    [Authorize(Roles = AppRoles.AdminOrStaff)]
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

        var user = await users.GetUserAsync(User);
        if (user is null)
            return RedirectToAction(nameof(Login));
        if (model.NewPassword == model.CurrentPassword)
        {
            ModelState.AddModelError(nameof(model.NewPassword), "Choose a password you haven't used here before.");
            return View(new ChangePasswordViewModel());
        }

        var result = await users.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
        if (!result.Succeeded)
        {
            foreach (var e in result.Errors)
                ModelState.AddModelError(e.Code == "PasswordMismatch" ? nameof(model.CurrentPassword) : string.Empty,
                    e.Code == "PasswordMismatch" ? "That isn't your current password." : e.Description);
            return View(new ChangePasswordViewModel());
        }

        // Keep this browser signed in with the new security stamp; every other session is signed out.
        await signIn.RefreshSignInAsync(user);
        logger.LogInformation("Admin {UserId} changed their password", user.Id);
        TempData["Message"] = "Password changed. Any other devices logged in as you have been signed out.";
        return RedirectToAction(nameof(Password));
    }
}
