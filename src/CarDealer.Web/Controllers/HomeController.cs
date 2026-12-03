using System.Diagnostics;
using CarDealer.Web.Data;
using CarDealer.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CarDealer.Web.Controllers;

public class HomeController(AppDbContext db, Microsoft.Extensions.Options.IOptions<MarketplaceOptions> marketplace) : Controller
{
    public async Task<IActionResult> Index()
    {
        var listed = CarQuery.Listed(db.Cars.AsNoTracking());

        var featured = await listed.Where(c => c.Featured)
            .OrderByDescending(c => c.UpdatedAt)
            .Take(4)
            .Include(c => c.Photos).Include(c => c.Seller)
            .ToListAsync();

        var featuredIds = featured.Select(c => c.Id).ToList();
        var latest = await listed.Where(c => !featuredIds.Contains(c.Id))
            .OrderByDescending(c => c.CreatedAt)
            .Take(8)
            .Include(c => c.Photos).Include(c => c.Seller)
            .ToListAsync();

        var makes = await listed.GroupBy(c => c.Make)
            .OrderByDescending(g => g.Count()).ThenBy(g => g.Key)
            .Select(g => new MakeCount(g.Key, g.Count()))
            .ToListAsync();
        // "Top manufacturers": the order set under Brands & models; hidden brands are left out.
        var brands = await db.CarBrands.AsNoTracking().ToListAsync();
        CarBrand? Brand(string make) => brands.FirstOrDefault(b => string.Equals(b.Name, make, StringComparison.OrdinalIgnoreCase));
        var topBrands = makes.Where(m => Brand(m.Make)?.IsActive != false).OrderBy(m => Brand(m.Make)?.SortOrder ?? int.MaxValue).ToList();
        var reviews = db.Testimonials.AsNoTracking().Where(t => t.IsActive);

        var dealers = marketplace.Value.Enabled
            ? await db.Sellers.AsNoTracking()
                .Where(s => s.Type == SellerType.Dealer && s.Status == SellerStatus.Approved)
                .OrderByDescending(s => s.Cars.Count(c => c.IsActive && (c.Status == CarStatus.Available || c.Status == CarStatus.Reserved)))
                .Take(8).ToListAsync()
            : new List<Seller>();

        return View(new HomeViewModel
        {
            Dealers = dealers,
            Featured = featured,
            Latest = latest,
            Makes = makes,
            StockCount = makes.Sum(m => m.Count),
            TopBrands = topBrands,
            Rating = await reviews.AnyAsync() ? await reviews.AverageAsync(t => (double)t.Rating) : null,
            Enquiry = new EnquiryForm(),
            Testimonials = await reviews
                .OrderBy(t => t.SortOrder).ThenBy(t => t.Id).Take(6).ToListAsync(),
        });
    }

    /// <summary>The About page, written on the admin Settings page. Not found until it has some text.</summary>
    [HttpGet("/about")]
    public IActionResult About([FromServices] Microsoft.Extensions.Options.IOptions<DealerOptions> dealer)
    {
        if (!dealer.Value.HasAboutPage)
            return NotFound();
        return View(dealer.Value);
    }

    public IActionResult Privacy() => View();

    [HttpGet("/terms")]
    public IActionResult Terms() => View();

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
