using System.Diagnostics;
using CarDealer.Web.Data;
using CarDealer.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CarDealer.Web.Controllers;

public class HomeController(AppDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var latest = await CarQuery.Apply(db.Cars.AsNoTracking(), new CarSearch())
            .Take(6)
            .Include(c => c.Photos)
            .ToListAsync();

        return View(latest);
    }

    public IActionResult Privacy() => View();

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
