using System.Text.RegularExpressions;
using CarDealer.Web.Data;
using CarDealer.Web.Models;
using CarDealer.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CarDealer.Web.Controllers;

/// <summary>The equipment list cars can tick (heated seats, sat nav...). Staff add and edit; administrators delete.</summary>
[Authorize(Roles = AppRoles.AdminOrStaff)]
[OwnerOnly]
[Route("admin/features")]
public partial class AdminFeaturesController(AppDbContext db) : Controller
{
    private const int DefaultPageSize = 25;

    [HttpGet("")]
    public async Task<IActionResult> Index(string? search, string? sort, int? pageSize, int page = 1)
    {
        var query = db.Features.AsNoTracking().Select(f => new FeatureRow
        {
            Id = f.Id, Name = f.Name, Icon = f.Icon, Group = f.Group, SortOrder = f.SortOrder, IsActive = f.IsActive,
            CarCount = f.Cars.Count, CreatedAt = f.CreatedAt,
        });
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(f => f.Name.Contains(search.Trim()));
        query = query.SortBy(sort, f => f.Name, f => f.Id, q => q.OrderBy(f => f.SortOrder).ThenBy(f => f.Name));

        var size = ListSort.NormalizePageSize(pageSize, DefaultPageSize);
        ViewData["Search"] = search;
        ViewData["CanReorder"] = string.IsNullOrWhiteSpace(search) && ListSort.Normalize(sort).Length == 0;
        return View(await PagedList<FeatureRow>.CreateAsync(query, page, size));
    }

    [HttpPost("save")]
    public async Task<IActionResult> Save(int id, string? name, string? icon, FeatureGroup group, bool isActive, string? returnUrl)
    {
        name = name?.Trim();
        if (string.IsNullOrEmpty(name) || name.Length > 80)
        {
            TempData["Error"] = "Please enter a feature name (up to 80 characters).";
            return Back(returnUrl);
        }
        if (await db.Features.AnyAsync(f => f.Name == name && f.Id != id))
        {
            TempData["Error"] = $"There's already a feature called \"{name}\".";
            return Back(returnUrl);
        }
        icon = string.IsNullOrWhiteSpace(icon) ? null : icon.Trim();
        if (icon is not null && !IconClass().IsMatch(icon))
            icon = null;
        if (!Enum.IsDefined(group))
            group = FeatureGroup.Comfort;

        Feature? feature;
        if (id == 0)
        {
            feature = new Feature { SortOrder = (await db.Features.MaxAsync(f => (int?)f.SortOrder) ?? 0) + 1 };
            db.Features.Add(feature);
        }
        else
        {
            feature = await db.Features.FirstOrDefaultAsync(f => f.Id == id);
            if (feature is null)
                return NotFound();
        }
        feature.Name = name;
        feature.Icon = icon;
        feature.Group = group;
        feature.IsActive = isActive;
        await db.SaveChangesAsync();

        TempData["Message"] = id == 0 ? $"\"{name}\" added." : $"\"{name}\" saved.";
        return Back(returnUrl);
    }

    [HttpPost("{id:int}/toggle")]
    public async Task<IActionResult> Toggle(int id, string? returnUrl)
    {
        var feature = await db.Features.FirstOrDefaultAsync(f => f.Id == id);
        if (feature is null)
            return NotFound();
        feature.IsActive = !feature.IsActive;
        await db.SaveChangesAsync();
        TempData["Message"] = feature.IsActive ? $"\"{feature.Name}\" is shown again." : $"\"{feature.Name}\" is hidden: it can't be ticked on cars and isn't shown on the website.";
        return Back(returnUrl);
    }

    [HttpPost("order")]
    public async Task<IActionResult> Reorder([FromBody] ReorderRequest request)
    {
        var all = await db.Features.OrderBy(f => f.SortOrder).ThenBy(f => f.Name).ToListAsync();
        if (!DisplayOrder.Apply(all, request.Ids, request.Offset, f => f.Id, (f, order) => f.SortOrder = order))
            return Conflict();
        await db.SaveChangesAsync();
        return Ok();
    }

    /// <summary>Removes the feature from every car too. Administrators only.</summary>
    [HttpPost("{id:int}/delete")]
    [AdminOnly]
    public async Task<IActionResult> Delete(int id, string? returnUrl)
    {
        var feature = await db.Features.FirstOrDefaultAsync(f => f.Id == id);
        if (feature is null)
            return NotFound();
        db.Features.Remove(feature);
        await db.SaveChangesAsync();
        TempData["Message"] = $"\"{feature.Name}\" deleted.";
        return Back(returnUrl);
    }

    private IActionResult Back(string? returnUrl) =>
        Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToAction(nameof(Index));

    private static readonly Regex IconClassPattern = new("^bi-[a-z0-9-]{1,50}$", RegexOptions.Compiled);
    private static Regex IconClass() => IconClassPattern;
}

public class FeatureRow
{
    public int Id { get; init; }
    public string Name { get; init; } = "";
    public string? Icon { get; init; }
    public FeatureGroup Group { get; init; }
    public int SortOrder { get; init; }
    public bool IsActive { get; init; }
    public int CarCount { get; init; }
    public DateTime CreatedAt { get; init; }
}
