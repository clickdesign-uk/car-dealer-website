using CarDealer.Web.Data;
using CarDealer.Web.Models;
using CarDealer.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CarDealer.Web.Controllers;

/// <summary>Marketplace owner: dealers and private sellers - approve, suspend, commission, details.</summary>
[Authorize(Roles = AppRoles.AdminOrStaff), OwnerOnly]
[Route("admin/sellers")]
public class AdminSellersController(
    AppDbContext db,
    SellerLogos logos,
    EmailSender email,
    SiteUrl siteUrl,
    IOptions<MarketplaceOptions> marketplace,
    IOptions<DealerOptions> dealer,
    UserManager<ApplicationUser> users,
    ILogger<AdminSellersController> logger) : Controller
{
    public record SellerRow(Seller Seller, int LiveCars, int AllCars, string? LoginEmail);

    // GET /admin/sellers?type=Dealer&status=Pending
    [HttpGet("")]
    public async Task<IActionResult> Index(SellerType? type, SellerStatus? status)
    {
        var query = db.Sellers.AsNoTracking().AsQueryable();
        if (type is SellerType t) query = query.Where(s => s.Type == t);
        if (status is SellerStatus st) query = query.Where(s => s.Status == st);

        var rows = await query
            .OrderBy(s => s.Status == SellerStatus.Pending ? 0 : 1).ThenBy(s => s.Name)
            .Select(s => new SellerRow(
                s,
                s.Cars.Count(c => c.IsActive && (c.Status == CarStatus.Available || c.Status == CarStatus.Reserved)),
                s.Cars.Count,
                db.Users.Where(u => u.SellerId == s.Id).OrderBy(u => u.Id).Select(u => u.Email).FirstOrDefault()))
            .ToListAsync();

        ViewData["Type"] = type;
        ViewData["StatusFilter"] = status;
        return View(rows);
    }

    // ---------------------------------------------------------------- add a dealer directly

    [HttpGet("new")]
    public IActionResult Create() =>
        View(new SellerSignupForm { Type = SellerType.Dealer, AcceptTerms = true });

    [HttpPost("new")]
    public async Task<IActionResult> Create(SellerSignupForm form)
    {
        ModelState.Remove(nameof(form.AcceptTerms));
        if (!ModelState.IsValid)
            return View(form);

        var commission = form.Type == SellerType.Dealer
            ? marketplace.Value.DealerCommissionPercent
            : marketplace.Value.PrivateCommissionPercent;
        var created = await SellerAccounts.CreateAsync(db, users, form.Type, SellerStatus.Approved, form.Name, form.Email,
            form.Password, form.Phone, form.Postcode, form.Address, form.Website, commission);
        if (created is null)
        {
            ModelState.AddModelError(nameof(form.Email), "There's already a login with this email.");
            return View(form);
        }

        logger.LogInformation("Owner added seller {SellerId}", created.Value.Seller.Id);
        TempData["Message"] = $"{created.Value.Seller.Name} added. Send them the login email and temporary password, and ask them to change it.";
        return RedirectToAction(nameof(Index));
    }

    // ---------------------------------------------------------------- edit

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Edit(int id)
    {
        var seller = await db.Sellers.FindAsync(id);
        if (seller is null) return NotFound();
        await AddDetailsAsync(seller);
        return View(seller);
    }

    [HttpPost("{id:int}")]
    public async Task<IActionResult> Edit(int id, [Bind("Name,Email,Phone,ShowPhone,WhatsApp,Address,Postcode,About,Website,CommissionPercent,Type")] Seller input,
        IFormFile? logo, string? whatsAppCode, [Bind(Prefix = "hours")] OpeningHoursForm hours)
    {
        var seller = await db.Sellers.FindAsync(id);
        if (seller is null) return NotFound();
        ModelState.Remove(nameof(Seller.Slug));
        var whatsApp = ModelState.ReadWhatsApp(nameof(input.WhatsApp), whatsAppCode, input.WhatsApp);
        var openingHours = ModelState.ReadOpeningHours(hours, maxLength: 300);
        if (!ModelState.IsValid)
        {
            input.Id = id;
            input.Status = seller.Status;
            input.CreatedAt = seller.CreatedAt;
            ViewData["Hours"] = hours;
            input.Slug = seller.Slug;
            input.LogoFileName = seller.LogoFileName;
            await AddDetailsAsync(input);
            return View(input);
        }

        if (seller.Name != input.Name.Trim())
            seller.Slug = await SellerAccounts.UniqueSlugAsync(db, input.Name, id);
        seller.Name = input.Name.Trim();
        seller.Email = input.Email.Trim().ToLowerInvariant();
        seller.Phone = SellerAccounts.Blank(input.Phone);
        seller.ShowPhone = input.ShowPhone;
        seller.WhatsApp = whatsApp;
        seller.Address = SellerAccounts.Blank(input.Address);
        seller.Postcode = SellerAccounts.Blank(input.Postcode)?.ToUpperInvariant();
        seller.OpeningHours = openingHours;
        seller.About = SellerAccounts.Blank(input.About);
        seller.Website = SellerAccounts.Blank(input.Website);
        seller.CommissionPercent = input.CommissionPercent;
        seller.Type = input.Type;

        if (logo is not null)
        {
            try { seller.LogoFileName = await logos.SaveAsync(id, logo, seller.LogoFileName); }
            catch (PhotoRejectedException ex) { TempData["Error"] = ex.Message; }
        }

        await db.SaveChangesAsync();
        TempData["Message"] = $"{seller.Name} saved.";
        return RedirectToAction(nameof(Index));
    }

    // ---------------------------------------------------------------- approve / suspend

    [HttpPost("{id:int}/approve")]
    public async Task<IActionResult> Approve(int id)
    {
        var seller = await db.Sellers.FindAsync(id);
        if (seller is null) return NotFound();

        var wasPending = seller.Status == SellerStatus.Pending;
        seller.Status = SellerStatus.Approved;
        seller.ApprovedAt ??= DateTime.UtcNow;
        await db.SaveChangesAsync();

        if (wasPending)
        {
            await email.TrySendAsync(seller.Email, $"You're live on {dealer.Value.Name}",
                $"Good news - {seller.Name} has been approved on {dealer.Value.Name}.\n\n" +
                $"Your cars now show on the site. Manage them here: {siteUrl.Absolute(Request, "/admin/cars")}\n");
        }
        logger.LogInformation("Seller {SellerId} approved", id);
        TempData["Message"] = $"{seller.Name} approved. Their cars are now live.";
        return RedirectToAction(nameof(Edit), new { id });
    }

    [HttpPost("{id:int}/suspend")]
    public async Task<IActionResult> Suspend(int id)
    {
        var seller = await db.Sellers.FindAsync(id);
        if (seller is null) return NotFound();

        seller.Status = SellerStatus.Suspended;
        await db.SaveChangesAsync();
        logger.LogInformation("Seller {SellerId} suspended", id);
        TempData["Message"] = $"{seller.Name} suspended: their cars are hidden and they can't log in.";
        return RedirectToAction(nameof(Edit), new { id });
    }

    [HttpPost("{id:int}/delete")]
    public async Task<IActionResult> Delete(int id)
    {
        var seller = await db.Sellers.Include(s => s.Cars).FirstOrDefaultAsync(s => s.Id == id);
        if (seller is null) return NotFound();
        if (seller.Cars.Count > 0)
        {
            TempData["Error"] = "Delete or move this seller's cars first, or suspend the seller instead.";
            return RedirectToAction(nameof(Edit), new { id });
        }

        logos.Delete(seller.LogoFileName);
        db.Sellers.Remove(seller); // their logins are removed with them
        await db.SaveChangesAsync();
        TempData["Message"] = $"{seller.Name} deleted.";
        return RedirectToAction(nameof(Index));
    }

    private async Task AddDetailsAsync(Seller seller)
    {
        ViewData["Logins"] = await db.Users.AsNoTracking().Where(u => u.SellerId == seller.Id).OrderBy(u => u.Email).ToListAsync();
        ViewData["LiveCars"] = await db.Cars.CountAsync(c => c.IsActive && c.SellerId == seller.Id && (c.Status == CarStatus.Available || c.Status == CarStatus.Reserved));
        ViewData["AllCars"] = await db.Cars.CountAsync(c => c.SellerId == seller.Id);
    }
}
