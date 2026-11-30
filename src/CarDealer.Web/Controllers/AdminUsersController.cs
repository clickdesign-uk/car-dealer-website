using CarDealer.Web.Data;
using CarDealer.Web.Models;
using CarDealer.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CarDealer.Web.Controllers;

/// <summary>Staff logins. Everyone with a login can manage cars, enquiries and other logins.</summary>
[Authorize]
[Route("admin/users")]
public class AdminUsersController(AppDbContext db, CurrentUser me, IOptions<DemoOptions> demo, ILogger<AdminUsersController> logger) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        ViewData["Users"] = await me.Logins(db).AsNoTracking().OrderBy(u => u.Email).ToListAsync();
        ViewData["CurrentUserId"] = AdminSession.UserId(User);
        return View(new NewStaffViewModel());
    }

    [HttpPost("")]
    public async Task<IActionResult> Create(NewStaffViewModel model)
    {
        if (BlockedOnDemo())
            return RedirectToAction(nameof(Index));

        var email = (model.Email ?? "").Trim().ToLowerInvariant();
        if (ModelState.IsValid && await db.AdminUsers.AnyAsync(u => u.Email == email))
            ModelState.AddModelError(nameof(model.Email), "There's already a login with this email.");

        if (!ModelState.IsValid)
        {
            ViewData["Users"] = await me.Logins(db).AsNoTracking().OrderBy(u => u.Email).ToListAsync();
            ViewData["CurrentUserId"] = AdminSession.UserId(User);
            return View(nameof(Index), model);
        }

        var user = new AdminUser { Email = email, SellerId = me.SellerId };
        AdminSession.SetPassword(user, model.Password);
        db.AdminUsers.Add(user);
        await db.SaveChangesAsync();

        logger.LogInformation("Admin {By} added login {UserId}", AdminSession.UserId(User), user.Id);
        TempData["Message"] = $"Login added for {email}. Give them the temporary password and ask them to change it after logging in.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("{id:int}/password")]
    public async Task<IActionResult> ResetPassword(int id, string? password)
    {
        if (BlockedOnDemo())
            return RedirectToAction(nameof(Index));

        var user = await me.Logins(db).FirstOrDefaultAsync(u => u.Id == id);
        if (user is null)
            return NotFound();
        if (string.IsNullOrEmpty(password) || password.Length < AdminSession.MinPasswordLength)
        {
            TempData["Error"] = $"The new password must be at least {AdminSession.MinPasswordLength} characters.";
            return RedirectToAction(nameof(Index));
        }

        AdminSession.SetPassword(user, password);
        await db.SaveChangesAsync();

        logger.LogInformation("Admin {By} reset the password for login {UserId}", AdminSession.UserId(User), user.Id);
        TempData["Message"] = $"Password reset for {user.Email}. They've been signed out everywhere.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("{id:int}/delete")]
    public async Task<IActionResult> Delete(int id)
    {
        if (BlockedOnDemo())
            return RedirectToAction(nameof(Index));

        if (id == AdminSession.UserId(User))
        {
            TempData["Error"] = "You can't remove your own login.";
            return RedirectToAction(nameof(Index));
        }
        var user = await me.Logins(db).FirstOrDefaultAsync(u => u.Id == id);
        if (user is null)
            return NotFound();
        if (await me.Logins(db).CountAsync() <= 1)
        {
            TempData["Error"] = "There must always be at least one login.";
            return RedirectToAction(nameof(Index));
        }

        db.AdminUsers.Remove(user);
        await db.SaveChangesAsync();

        logger.LogInformation("Admin {By} removed login {UserId}", AdminSession.UserId(User), id);
        TempData["Message"] = $"{user.Email} can no longer log in.";
        return RedirectToAction(nameof(Index));
    }

    private bool BlockedOnDemo()
    {
        if (!demo.Value.Enabled)
            return false;
        TempData["Error"] = "Staff logins can't be changed on the demo site.";
        return true;
    }
}
