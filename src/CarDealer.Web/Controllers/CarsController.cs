using CarDealer.Web.Data;
using CarDealer.Web.Models;
using CarDealer.Web.Services.VehicleData;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CarDealer.Web.Controllers;

[Route("cars")]
public class CarsController(AppDbContext db, MotHistoryClient motHistory, ILogger<CarsController> logger) : Controller
{
    public const int PageSize = 12;

    // GET /cars?Make=Ford&MaxPrice=10000&Sort=price-asc&Page=2
    [HttpGet("")]
    public async Task<IActionResult> Index([FromQuery] CarSearch search)
    {
        search.Page = Math.Max(1, search.Page);

        var query = CarQuery.Apply(db.Cars.AsNoTracking(), search);
        var total = await query.CountAsync();

        var cars = await query
            .Skip((search.Page - 1) * PageSize)
            .Take(PageSize)
            .Include(c => c.Photos)
            .Include(c => c.Seller)
            .ToListAsync();

        var makes = await CarQuery.Listed(db.Cars.AsNoTracking())
            .Select(c => c.Make)
            .Distinct()
            .OrderBy(m => m)
            .ToListAsync();

        var listed = CarQuery.Listed(db.Cars.AsNoTracking());
        var models = string.IsNullOrWhiteSpace(search.Make) ? new List<string>()
            : await listed.Where(c => c.Make == search.Make).Select(c => c.Model).Distinct().OrderBy(m => m).ToListAsync();
        var variants = string.IsNullOrWhiteSpace(search.Make) || string.IsNullOrWhiteSpace(search.Model) ? new List<string>()
            : await listed.Where(c => c.Make == search.Make && c.Model == search.Model && c.Variant != null)
                .Select(c => c.Variant!).Distinct().OrderBy(v => v).ToListAsync();
        var colours = await listed.Where(c => c.Colour != null).Select(c => c.Colour!).Distinct().OrderBy(c => c).ToListAsync();

        // Marketplace: dealers with cars listed, for the "Dealer" filter.
        ViewData["Dealers"] = await db.Sellers.AsNoTracking()
            .Where(x => x.Type == SellerType.Dealer && x.Status == SellerStatus.Approved &&
                        x.Cars.Any(c => c.IsActive && (c.Status == CarStatus.Available || c.Status == CarStatus.Reserved)))
            .OrderBy(x => x.Name)
            .Select(x => new KeyValuePair<string, string>(x.Slug, x.Name))
            .ToListAsync();

        return View(new CarListViewModel
        {
            Search = search,
            Cars = cars,
            Makes = makes,
            Models = models,
            Variants = variants,
            Colours = colours,
            Total = total,
            PageSize = PageSize,
        });
    }

    // GET /cars/models?make=Ford  ->  models in stock, for the home page search
    [HttpGet("models")]
    public async Task<IActionResult> Models(string? make) =>
        Json(await CarQuery.Listed(db.Cars.AsNoTracking()).Where(c => c.Make == make).Select(c => c.Model).Distinct().OrderBy(m => m).ToListAsync());

    // GET /cars/12/2019-ford-fiesta-1-0-ecoboost-titanium
    [HttpGet("{id:int}/{slug?}")]
    public async Task<IActionResult> Details(int id, string? slug)
    {
        // Sold cars stay viewable (with a "sold" note) so old links still work.
        var car = await CarQuery.Viewable(db.Cars.AsNoTracking())
            .Include(c => c.Photos)
            .Include(c => c.Seller)
            .Include(c => c.Features).ThenInclude(f => f.Feature)
            .AsSplitQuery()
            .FirstOrDefaultAsync(c => c.Id == id);

        if (car is null)
            return NotFound();

        // Keep one address per car for Google: redirect old or missing slugs.
        if (slug != car.Slug)
            return RedirectToActionPermanent(nameof(Details), new { id, slug = car.Slug });

        ViewData["Mot"] = await TryGetMotHistoryAsync(car);
        ViewData["Enquiry"] = new EnquiryForm { CarId = car.Id };
        if (car.SellerId is int sellerId)
            ViewData["SellerCarCount"] = await CarQuery.Listed(db.Cars).CountAsync(c => c.SellerId == sellerId);
        return View(car);
    }

    /// <summary>MOT history is a nice extra: if DVSA is slow or down, the page still loads without it.</summary>
    private async Task<MotHistory?> TryGetMotHistoryAsync(Car car)
    {
        if (car.Registration is null || !motHistory.IsConfigured)
            return null;
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(HttpContext.RequestAborted);
            timeout.CancelAfter(TimeSpan.FromSeconds(5));
            return await motHistory.GetHistoryAsync(car.Registration, timeout.Token);
        }
        catch (Exception ex) when (ex is VehicleDataException or HttpRequestException or OperationCanceledException)
        {
            logger.LogWarning(ex, "Could not load MOT history for car {CarId}", car.Id);
            return null;
        }
    }
}
