using CarDealer.Web.Data;
using CarDealer.Web.Models;
using CarDealer.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CarDealer.Web.Controllers;

/// <summary>Marketplace: a dealer's or private seller's own details (shown on their adverts and dealer page).</summary>
[Authorize(Roles = AppRoles.AdminOrStaff)]
[Route("admin/profile")]
public class AdminProfileController(AppDbContext db, CurrentUser me, SellerLogos logos) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var seller = await me.SellerAsync(db);
        if (seller is null)
            return RedirectToAction("Index", "AdminBranding"); // the site owner edits the site's branding instead

        ViewData["Seller"] = seller;
        return View(new SellerProfileForm
        {
            Name = seller.Name, Email = seller.Email, Phone = seller.Phone, ShowPhone = seller.ShowPhone,
            WhatsApp = seller.WhatsApp, Address = seller.Address, Postcode = seller.Postcode ?? "",
            OpeningHours = seller.OpeningHours, About = seller.About, Website = seller.Website,
        });
    }

    [HttpPost("")]
    public async Task<IActionResult> Index(SellerProfileForm form, IFormFile? logo, string? whatsAppCode,
        [Bind(Prefix = "hours")] OpeningHoursForm hours, CancellationToken ct)
    {
        var seller = await me.SellerAsync(db);
        if (seller is null)
            return RedirectToAction("Index", "AdminBranding");
        var whatsApp = ModelState.ReadWhatsApp(nameof(form.WhatsApp), whatsAppCode, form.WhatsApp);
        var openingHours = ModelState.ReadOpeningHours(hours, maxLength: 300);
        if (!ModelState.IsValid)
        {
            ViewData["Hours"] = hours;
            ViewData["Seller"] = seller;
            return View(form);
        }

        if (seller.Name != form.Name.Trim())
            seller.Slug = await SellerAccounts.UniqueSlugAsync(db, form.Name, seller.Id);
        seller.Name = form.Name.Trim();
        seller.Email = form.Email.Trim().ToLowerInvariant();
        seller.Phone = SellerAccounts.Blank(form.Phone);
        seller.ShowPhone = form.ShowPhone;
        seller.WhatsApp = whatsApp;
        seller.Postcode = form.Postcode.Trim().ToUpperInvariant();

        // Private sellers only share their postcode area; the rest is for dealers.
        if (seller.IsDealer)
        {
            seller.Address = SellerAccounts.Blank(form.Address);
            seller.OpeningHours = openingHours;
            seller.About = SellerAccounts.Blank(form.About);
            seller.Website = SellerAccounts.Blank(form.Website);
            if (logo is not null)
            {
                try { seller.LogoFileName = await logos.SaveAsync(seller.Id, logo, seller.LogoFileName, ct); }
                catch (PhotoRejectedException ex) { TempData["Error"] = ex.Message; }
            }
        }

        await db.SaveChangesAsync(ct);
        TempData["Message"] = "Your details are saved.";
        return RedirectToAction(nameof(Index));
    }
}
