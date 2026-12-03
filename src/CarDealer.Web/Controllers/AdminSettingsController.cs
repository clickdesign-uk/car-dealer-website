using CarDealer.Web.Data;
using CarDealer.Web.Models;
using CarDealer.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CarDealer.Web.Controllers;

/// <summary>
/// Website name, contact details, home page banner, Google text, social links, footer and the About page.
/// The site's administrators only. Empty fields fall back to the "Dealer" configuration.
/// </summary>
[Authorize(Roles = AppRoles.AdminOrStaff)]
[AdminOnly(OwnerOnly = true)]
[Route("admin/settings")]
public class AdminSettingsController(
    AppDbContext db,
    SiteSettingsStore store,
    IOptionsMonitor<DealerOptions> config,
    CurrentUser me,
    IOptions<DemoOptions> demo,
    ILogger<AdminSettingsController> logger) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        ViewData["Defaults"] = config.CurrentValue;
        return View(await db.SiteSettings.AsNoTracking().OrderBy(s => s.Id).FirstOrDefaultAsync() ?? new SiteSettings());
    }

    [HttpPost("")]
    public async Task<IActionResult> Index(SiteSettings input, string? whatsAppCode, [Bind(Prefix = "hours")] OpeningHoursForm hours)
    {
        if (demo.Value.Enabled)
        {
            TempData["Error"] = "Website settings can't be changed on the demo site.";
            return RedirectToAction(nameof(Index));
        }
        input.WhatsApp = ModelState.ReadWhatsApp(nameof(input.WhatsApp), whatsAppCode, input.WhatsApp);
        input.OpeningHours = ModelState.ReadOpeningHours(hours, maxLength: 500);
        if (!string.IsNullOrWhiteSpace(input.PrimaryColour) && Branding.ThemeCssFor(input.PrimaryColour) is null)
            ModelState.AddModelError(nameof(input.PrimaryColour), "Use a colour code like #d62839.");
        if (!string.IsNullOrWhiteSpace(input.MapUrl) && !DealerOptions.IsWebAddress(input.MapUrl))
            ModelState.AddModelError(nameof(input.MapUrl), "Google Maps link: use a full web address starting with https://");
        foreach (var (field, label, value) in new[]
                 {
                     (nameof(input.FacebookUrl), "Facebook", input.FacebookUrl), (nameof(input.InstagramUrl), "Instagram", input.InstagramUrl),
                     (nameof(input.TwitterUrl), "X (Twitter)", input.TwitterUrl), (nameof(input.YouTubeUrl), "YouTube", input.YouTubeUrl),
                     (nameof(input.TikTokUrl), "TikTok", input.TikTokUrl), (nameof(input.LinkedInUrl), "LinkedIn", input.LinkedInUrl),
                 })
        {
            if (!string.IsNullOrWhiteSpace(value) && !DealerOptions.IsWebAddress(value))
                ModelState.AddModelError(field, label + ": use a full web address starting with https://");
        }
        if (!ModelState.IsValid)
        {
            ViewData["Defaults"] = config.CurrentValue;
            ViewData["Hours"] = hours;
            return View(input);
        }

        var row = await db.SiteSettings.OrderBy(s => s.Id).FirstOrDefaultAsync();
        if (row is null)
        {
            row = new SiteSettings();
            db.SiteSettings.Add(row);
        }
        Copy(input, row);
        row.UpdatedAt = DateTime.UtcNow;
        row.UpdatedBy = me.DisplayName;
        await db.SaveChangesAsync();
        store.Refresh();

        logger.LogInformation("Website settings changed by {User}", User.Identity?.Name);
        TempData["Message"] = "Website settings saved. The changes are live now.";
        return RedirectToAction(nameof(Index));
    }

    private static void Copy(SiteSettings from, SiteSettings to)
    {
        static string? T(string? v) => string.IsNullOrWhiteSpace(v) ? null : v.Trim();
        to.Name = T(from.Name);
        to.Tagline = T(from.Tagline);
        to.Phone = T(from.Phone);
        to.Email = T(from.Email)?.ToLowerInvariant();
        to.WhatsApp = T(from.WhatsApp);
        to.Address = T(from.Address);
        to.OpeningHours = T(from.OpeningHours);
        to.MapUrl = T(from.MapUrl);
        to.PrimaryColour = T(from.PrimaryColour);
        to.FcaStatement = T(from.FcaStatement);
        to.BannerTitle = T(from.BannerTitle);
        to.BannerSubtitle = T(from.BannerSubtitle);
        to.MetaTitle = T(from.MetaTitle);
        to.MetaDescription = T(from.MetaDescription);
        to.MetaKeywords = T(from.MetaKeywords);
        to.GoogleSiteVerification = T(from.GoogleSiteVerification);
        to.FacebookUrl = T(from.FacebookUrl);
        to.InstagramUrl = T(from.InstagramUrl);
        to.TwitterUrl = T(from.TwitterUrl);
        to.YouTubeUrl = T(from.YouTubeUrl);
        to.TikTokUrl = T(from.TikTokUrl);
        to.LinkedInUrl = T(from.LinkedInUrl);
        to.FooterAbout = T(from.FooterAbout);
        to.FooterCopyright = T(from.FooterCopyright);
    }
}
