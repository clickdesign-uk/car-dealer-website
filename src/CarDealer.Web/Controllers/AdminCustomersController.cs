using CarDealer.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CarDealer.Web.Controllers;

/// <summary>
/// Public customer accounts (Identity users with the Customer role). Staff can look; only administrators
/// deactivate or delete accounts. Site owner only (on a marketplace, dealers don't see the site's customers).
/// </summary>
[Authorize(Roles = AppRoles.AdminOrStaff)]
[OwnerOnly]
[Route("admin/customers")]
public class AdminCustomersController(AppDbContext db, UserManager<ApplicationUser> users, ILogger<AdminCustomersController> logger) : Controller
{
    private const int DefaultPageSize = 25;

    // GET /admin/customers?search=smith&active=true&sort=name&pageSize=50&page=2
    [HttpGet("")]
    public async Task<IActionResult> Index(string? search, bool? active, string? sort, int? pageSize, int page = 1)
    {
        var query = db.CustomerUsers().AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(c => c.FullName.Contains(term) || c.Email!.Contains(term) || (c.PhoneNumber != null && c.PhoneNumber.Contains(term))
                                     || (c.Postcode != null && c.Postcode.Contains(term)));
        }
        if (active is bool a)
            query = query.Where(c => c.IsActive == a);
        query = ListSort.Normalize(sort) switch
        {
            ListSort.Oldest => query.OrderBy(c => c.CreatedAt).ThenBy(c => c.Id),
            ListSort.NameAsc => query.OrderBy(c => c.FullName).ThenBy(c => c.Id),
            ListSort.NameDesc => query.OrderByDescending(c => c.FullName).ThenByDescending(c => c.Id),
            ListSort.LastLogin => query.OrderByDescending(c => c.LastLoginAt).ThenBy(c => c.Id),
            _ => query.OrderByDescending(c => c.CreatedAt).ThenByDescending(c => c.Id),
        };

        var rows = query.Select(c => new CustomerRow
        {
            Id = c.Id, FullName = c.FullName, Email = c.Email ?? "", Phone = c.PhoneNumber, IsActive = c.IsActive,
            CreatedAt = c.CreatedAt, LastLoginAt = c.LastLoginAt,
            EnquiryCount = c.Enquiries.Count, SavedCount = c.SavedCars.Count,
        });
        ViewData["Search"] = search;
        ViewData["Active"] = active;
        return View(await PagedList<CustomerRow>.CreateAsync(rows, page, ListSort.NormalizePageSize(pageSize, DefaultPageSize)));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Details(int id)
    {
        var customer = await db.CustomerUsers().AsNoTracking().FirstOrDefaultAsync(c => c.Id == id);
        if (customer is null)
            return NotFound();

        ViewData["Enquiries"] = await db.Enquiries.AsNoTracking().Where(e => e.CustomerId == id)
            .OrderByDescending(e => e.CreatedAt).Take(100).ToListAsync();
        var savedIds = await db.SavedCars.AsNoTracking().Where(s => s.CustomerId == id)
            .OrderByDescending(s => s.CreatedAt).Select(s => s.CarId).ToListAsync();
        ViewData["Saved"] = (await db.Cars.AsNoTracking().Where(c => savedIds.Contains(c.Id)).Include(c => c.Photos).ToListAsync())
            .OrderBy(c => savedIds.IndexOf(c.Id)).ToList();
        return View(customer);
    }

    /// <summary>Deactivated customers are signed out straight away and can't sign in.</summary>
    [HttpPost("{id:int}/active")]
    [AdminOnly]
    public async Task<IActionResult> SetActive(int id, bool active, string? returnUrl)
    {
        var customer = await db.CustomerUsers().FirstOrDefaultAsync(c => c.Id == id);
        if (customer is null)
            return NotFound();

        customer.IsActive = active;
        await users.UpdateAsync(customer);
        if (!active)
            await users.UpdateSecurityStampAsync(customer); // signs them out everywhere

        logger.LogInformation("Admin {By} {Action} customer {CustomerId}", User.Identity?.Name, active ? "activated" : "deactivated", id);
        TempData["Message"] = active ? $"{customer.FullName}'s account is active again." : $"{customer.FullName}'s account has been deactivated.";
        return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToAction(nameof(Details), new { id });
    }

    /// <summary>Deletes the account and saved cars; their enquiries stay (no longer linked to an account).</summary>
    [HttpPost("{id:int}/delete")]
    [AdminOnly]
    public async Task<IActionResult> Delete(int id, string? returnUrl)
    {
        var customer = await db.CustomerUsers().FirstOrDefaultAsync(c => c.Id == id);
        if (customer is null)
            return NotFound();

        await users.DeleteAsync(customer);

        logger.LogInformation("Admin {By} deleted customer {CustomerId}", User.Identity?.Name, id);
        TempData["Message"] = $"{customer.FullName}'s account has been deleted.";
        var backToList = Url.IsLocalUrl(returnUrl) && !returnUrl!.StartsWith($"/admin/customers/{id}", StringComparison.OrdinalIgnoreCase);
        return backToList ? LocalRedirect(returnUrl!) : RedirectToAction(nameof(Index));
    }
}

public class CustomerRow
{
    public int Id { get; init; }
    public string FullName { get; init; } = "";
    public string Email { get; init; } = "";
    public string? Phone { get; init; }
    public bool IsActive { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime? LastLoginAt { get; init; }
    public int EnquiryCount { get; init; }
    public int SavedCount { get; init; }
}
