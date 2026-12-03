using CarDealer.Web.Data;
using CarDealer.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CarDealer.Web.Controllers;

/// <summary>Marketplace: the list of dealers and each dealer's page.</summary>
[Route("dealers")]
public class DealersController(AppDbContext db, IOptions<MarketplaceOptions> marketplace) : Controller
{
    public record DealerCard(Seller Dealer, int CarCount);

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        if (!marketplace.Value.Enabled)
            return NotFound();

        var dealers = await db.Sellers.AsNoTracking()
            .Where(s => s.Type == SellerType.Dealer && s.Status == SellerStatus.Approved)
            .OrderByDescending(s => s.Cars.Count(c => c.IsActive && (c.Status == CarStatus.Available || c.Status == CarStatus.Reserved)))
            .ThenBy(s => s.Name)
            .Select(s => new DealerCard(s, s.Cars.Count(c => c.IsActive && (c.Status == CarStatus.Available || c.Status == CarStatus.Reserved))))
            .ToListAsync();
        return View(dealers);
    }

    [HttpGet("{slug}")]
    public async Task<IActionResult> Details(string slug)
    {
        if (!marketplace.Value.Enabled)
            return NotFound();

        var dealer = await db.Sellers.AsNoTracking()
            .FirstOrDefaultAsync(s => s.Slug == slug && s.Type == SellerType.Dealer && s.Status == SellerStatus.Approved);
        if (dealer is null)
            return NotFound();

        var cars = await CarQuery.Apply(db.Cars.AsNoTracking(), new CarSearch())
            .Where(c => c.SellerId == dealer.Id)
            .Include(c => c.Photos).Include(c => c.Seller)
            .ToListAsync();

        ViewData["Cars"] = cars;
        ViewData["Enquiry"] = new EnquiryForm { SellerId = dealer.Id };
        return View(dealer);
    }
}
