using CarDealer.Web.Data;
using CarDealer.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CarDealer.Web.Controllers;

[Route("cars")]
public class CarsController(AppDbContext db) : Controller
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
            .ToListAsync();

        var makes = await CarQuery.Listed(db.Cars.AsNoTracking())
            .Select(c => c.Make)
            .Distinct()
            .OrderBy(m => m)
            .ToListAsync();

        return View(new CarListViewModel
        {
            Search = search,
            Cars = cars,
            Makes = makes,
            Total = total,
            PageSize = PageSize,
        });
    }

    // GET /cars/12/2019-ford-fiesta-1-0-ecoboost-titanium
    [HttpGet("{id:int}/{slug?}")]
    public async Task<IActionResult> Details(int id, string? slug)
    {
        var car = await db.Cars.AsNoTracking()
            .Include(c => c.Photos)
            .FirstOrDefaultAsync(c => c.Id == id && c.Status != CarStatus.Draft);

        if (car is null)
            return NotFound();

        // Keep one address per car for Google: redirect old or missing slugs.
        if (slug != car.Slug)
            return RedirectToActionPermanent(nameof(Details), new { id, slug = car.Slug });

        return View(car);
    }
}
