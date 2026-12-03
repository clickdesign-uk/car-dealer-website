using CarDealer.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CarDealer.Web.Controllers;

/// <summary>The About us page: heading, text and highlight cards, saved in the database. Site administrators only.</summary>
[Authorize(Roles = AppRoles.AdminOrStaff), AdminOnly(OwnerOnly = true)]
[Route("admin/about")]
public class AdminAboutController(AppDbContext db, SiteSettingsStore store, CurrentUser me, IOptions<DealerOptions> dealer, IOptions<DemoOptions> demo) : Controller
{
    public const int MaxHighlights = 6;

    [HttpGet("")]
    public IActionResult Index() => View(dealer.Value);

    [HttpPost("")]
    public async Task<IActionResult> Index(string? title, string? text, string?[]? icons, string?[]? titles, string?[]? texts)
    {
        if (demo.Value.Enabled)
        {
            TempData["Error"] = "The About page can't be changed on the demo site.";
            return RedirectToAction(nameof(Index));
        }

        var row = await db.SiteSettings.OrderBy(s => s.Id).FirstOrDefaultAsync();
        if (row is null)
            db.SiteSettings.Add(row = new SiteSettings());
        row.AboutTitle = Clean(title, 150);
        row.AboutText = Clean(text, 10_000);
        row.AboutHighlights = AboutHighlight.ToJson((titles ?? [])
            .Select((name, i) => new AboutHighlight(
                Clean(icons?.ElementAtOrDefault(i), 60) ?? "bi-check2-circle", Clean(name, 60) ?? "", Clean(texts?.ElementAtOrDefault(i), 200) ?? ""))
            .Where(h => h.Title.Length > 0).Take(MaxHighlights).ToList());
        row.UpdatedAt = DateTime.UtcNow;
        row.UpdatedBy = me.DisplayName;
        await db.SaveChangesAsync();
        store.Refresh();

        TempData["Message"] = row.AboutText is null ? "Saved. The About page is hidden until it has some text." : "About page saved. It's live now.";
        return RedirectToAction(nameof(Index));
    }

    private static string? Clean(string? value, int max)
    {
        value = value?.Trim();
        return string.IsNullOrEmpty(value) ? null : value[..Math.Min(value.Length, max)];
    }
}
