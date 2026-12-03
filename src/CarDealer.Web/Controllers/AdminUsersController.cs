using CarDealer.Web.Models;
using CarDealer.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CarDealer.Web.Controllers;

/// <summary>
/// Staff logins. Only administrators manage logins: add, rename, change role, reset passwords and remove.
/// Staff can do everything else in the admin. Roles are ASP.NET Core Identity roles (Admin / Staff).
/// </summary>
[Authorize(Roles = AppRoles.AdminOrStaff)]
[AdminOnly]
[Route("admin/users")]
public class AdminUsersController(
    AppDbContext db,
    UserManager<ApplicationUser> users,
    CurrentUser me,
    IOptions<DemoOptions> demo,
    ILogger<AdminUsersController> logger) : Controller
{
    private const int DefaultPageSize = 15;

    [HttpGet("")]
    public async Task<IActionResult> Index(string? search, string? sort, int? pageSize, int page = 1)
    {
        await AddListAsync(search, sort, pageSize, page);
        return View(new NewStaffViewModel());
    }

    [HttpPost("")]
    public async Task<IActionResult> Create(NewStaffViewModel model)
    {
        if (BlockedOnDemo())
            return RedirectToAction(nameof(Index));

        var email = (model.Email ?? "").Trim().ToLowerInvariant();
        if (ModelState.IsValid && await users.FindByEmailAsync(email) is not null)
            ModelState.AddModelError(nameof(model.Email), "There's already a login with this email.");

        if (ModelState.IsValid)
        {
            var user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                SellerId = me.SellerId,
                FullName = (model.FullName ?? "").Trim(),
            };
            var result = await users.CreateAsync(user, model.Password);
            if (result.Succeeded)
            {
                await users.AddToRoleAsync(user, model.IsAdmin ? AppRoles.Admin : AppRoles.Staff);
                logger.LogInformation("Admin {By} added login {UserId} ({Role})", me.UserId, user.Id, model.IsAdmin ? "admin" : "staff");
                TempData["Message"] = $"Login added for {email}. Give them the temporary password and ask them to change it after logging in.";
                return RedirectToAction(nameof(Index));
            }
            foreach (var e in result.Errors)
                ModelState.AddModelError(string.Empty, e.Description);
        }

        await AddListAsync(null, null, null, 1);
        return View(nameof(Index), model);
    }

    // POST /admin/users/5/edit  (name and role)
    [HttpPost("{id:int}/edit")]
    public async Task<IActionResult> Edit(int id, string? fullName, bool isAdmin, string? returnUrl)
    {
        if (BlockedOnDemo())
            return Back(returnUrl);

        var user = await me.Logins(db).FirstOrDefaultAsync(u => u.Id == id);
        if (user is null)
            return NotFound();

        var wasAdmin = await users.IsInRoleAsync(user, AppRoles.Admin);
        if (wasAdmin && !isAdmin)
        {
            if (id == me.UserId)
            {
                TempData["Error"] = "You can't remove your own administrator role. Ask another administrator.";
                return Back(returnUrl);
            }
            if (await CountAdminsAsync() <= 1)
            {
                TempData["Error"] = "There must always be at least one administrator.";
                return Back(returnUrl);
            }
        }

        var name = (fullName ?? "").Trim();
        user.FullName = name[..Math.Min(name.Length, 100)];
        await users.UpdateAsync(user);
        if (wasAdmin != isAdmin)
        {
            await users.RemoveFromRolesAsync(user, [AppRoles.Admin, AppRoles.Staff]);
            await users.AddToRoleAsync(user, isAdmin ? AppRoles.Admin : AppRoles.Staff);
        }

        logger.LogInformation("Admin {By} changed login {UserId} ({Role})", me.UserId, id, isAdmin ? "admin" : "staff");
        TempData["Message"] = $"{user.DisplayName} saved as {(isAdmin ? "an administrator" : "staff")}.";
        return Back(returnUrl);
    }

    [HttpPost("{id:int}/password")]
    public async Task<IActionResult> ResetPassword(int id, string? password, string? returnUrl)
    {
        if (BlockedOnDemo())
            return Back(returnUrl);

        var user = await me.Logins(db).FirstOrDefaultAsync(u => u.Id == id);
        if (user is null)
            return NotFound();
        if (string.IsNullOrEmpty(password) || password.Length < AppRoles.MinStaffPasswordLength)
        {
            TempData["Error"] = $"The new password must be at least {AppRoles.MinStaffPasswordLength} characters.";
            return Back(returnUrl);
        }

        var token = await users.GeneratePasswordResetTokenAsync(user);
        var result = await users.ResetPasswordAsync(user, token, password); // also changes the security stamp
        if (!result.Succeeded)
        {
            TempData["Error"] = string.Join(" ", result.Errors.Select(e => e.Description));
            return Back(returnUrl);
        }
        await users.SetLockoutEndDateAsync(user, null);

        logger.LogInformation("Admin {By} reset the password for login {UserId}", me.UserId, user.Id);
        TempData["Message"] = $"Password reset for {user.Email}. They've been signed out everywhere.";
        return Back(returnUrl);
    }

    [HttpPost("{id:int}/delete")]
    public async Task<IActionResult> Delete(int id, string? returnUrl)
    {
        if (BlockedOnDemo())
            return Back(returnUrl);

        if (id == me.UserId)
        {
            TempData["Error"] = "You can't remove your own login.";
            return Back(returnUrl);
        }
        var user = await me.Logins(db).FirstOrDefaultAsync(u => u.Id == id);
        if (user is null)
            return NotFound();
        if (await me.Logins(db).CountAsync() <= 1)
        {
            TempData["Error"] = "There must always be at least one login.";
            return Back(returnUrl);
        }
        if (await users.IsInRoleAsync(user, AppRoles.Admin) && await CountAdminsAsync() <= 1)
        {
            TempData["Error"] = "There must always be at least one administrator.";
            return Back(returnUrl);
        }

        await users.DeleteAsync(user);

        logger.LogInformation("Admin {By} removed login {UserId}", me.UserId, id);
        TempData["Message"] = $"{user.Email} can no longer log in.";
        return Back(returnUrl);
    }

    private Task<int> CountAdminsAsync() =>
        me.Logins(db).CountAsync(u => db.AdminUsers().Any(a => a.Id == u.Id));

    private async Task AddListAsync(string? search, string? sort, int? pageSize, int page)
    {
        var query = me.Logins(db).AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(u => u.Email!.Contains(term) || u.FullName.Contains(term));
        }
        query = ListSort.Normalize(sort) switch
        {
            ListSort.Oldest => query.OrderBy(u => u.CreatedAt).ThenBy(u => u.Id),
            ListSort.NameAsc => query.OrderBy(u => u.FullName == "" ? u.Email : u.FullName).ThenBy(u => u.Id),
            ListSort.NameDesc => query.OrderByDescending(u => u.FullName == "" ? u.Email : u.FullName).ThenByDescending(u => u.Id),
            ListSort.LastLogin => query.OrderByDescending(u => u.LastLoginAt).ThenBy(u => u.Id),
            _ => query.OrderByDescending(u => u.CreatedAt).ThenByDescending(u => u.Id),
        };
        var size = ListSort.NormalizePageSize(pageSize, DefaultPageSize);
        var list = await PagedList<ApplicationUser>.CreateAsync(query, page, size);
        var ids = list.Items.Select(u => u.Id).ToList();
        ViewData["Users"] = list;
        ViewData["AdminIds"] = (await db.AdminUsers().Where(u => ids.Contains(u.Id)).Select(u => u.Id).ToListAsync()).ToHashSet();
        ViewData["Search"] = search;
        ViewData["CurrentUserId"] = me.UserId;
    }

    private IActionResult Back(string? returnUrl) =>
        Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToAction(nameof(Index));

    private bool BlockedOnDemo()
    {
        if (!demo.Value.Enabled)
            return false;
        TempData["Error"] = "Staff logins can't be changed on the demo site.";
        return true;
    }
}
