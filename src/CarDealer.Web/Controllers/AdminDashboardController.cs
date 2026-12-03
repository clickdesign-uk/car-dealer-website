using System.Globalization;
using CarDealer.Web.Data;
using CarDealer.Web.Models;
using CarDealer.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CarDealer.Web.Controllers;

/// <summary>The admin home page: stock and enquiry figures, charts and recent activity.</summary>
[Authorize(Roles = AppRoles.AdminOrStaff)]
[Route("admin")]
public class AdminDashboardController(AppDbContext db, CurrentUser me) : Controller
{
    [HttpGet("")]
    [HttpGet("dashboard")]
    public async Task<IActionResult> Index()
    {
        ViewData["Title"] = "Dashboard";
        return View(await BuildAsync());
    }

    private async Task<DashboardData> BuildAsync()
    {
        var cars = me.Cars(db).AsNoTracking();
        var now = DateTime.UtcNow;
        var start = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(-11);
        var monthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);

        var byStatus = await cars.GroupBy(c => c.Status)
            .Select(g => new { Status = g.Key, Count = g.Count(), Value = g.Sum(c => c.Price), Sold = g.Sum(c => c.SoldPrice ?? c.Price) })
            .ToListAsync();
        int Count(params CarStatus[] s) => byStatus.Where(x => s.Contains(x.Status)).Sum(x => x.Count);

        var added = await cars.Where(c => c.CreatedAt >= start)
            .GroupBy(c => new { c.CreatedAt.Year, c.CreatedAt.Month })
            .Select(g => new { g.Key.Year, g.Key.Month, Count = g.Count() }).ToListAsync();
        var sold = await cars.Where(c => c.Status == CarStatus.Sold && c.SoldAt >= start)
            .GroupBy(c => new { c.SoldAt!.Value.Year, c.SoldAt!.Value.Month })
            .Select(g => new { g.Key.Year, g.Key.Month, Count = g.Count(), Value = g.Sum(c => c.SoldPrice ?? c.Price) }).ToListAsync();
        var months = Enumerable.Range(0, 12).Select(i => start.AddMonths(i)).ToList();
        var labels = months.Select(m => m.ToString("MMM yy", CultureInfo.InvariantCulture)).ToList();

        var inStock = cars.Where(c => c.Status == CarStatus.Available || c.Status == CarStatus.Reserved);
        var byFuel = await inStock.GroupBy(c => c.FuelType).Select(g => new { g.Key, Count = g.Count() }).ToListAsync();
        var byBody = await inStock.GroupBy(c => c.BodyType).Select(g => new { g.Key, Count = g.Count() }).ToListAsync();

        var enquiries = me.Enquiries(db).AsNoTracking();
        var enquiryStats = await enquiries.GroupBy(e => e.Status).Select(g => new { g.Key, Count = g.Count() }).ToListAsync();
        var statuses = Enum.GetValues<EnquiryStatus>();

        return new DashboardData
        {
            InStock = Count(CarStatus.Available, CarStatus.Reserved),
            Available = Count(CarStatus.Available),
            Reserved = Count(CarStatus.Reserved),
            Sold = Count(CarStatus.Sold),
            NotLive = Count(CarStatus.Draft, CarStatus.Pending, CarStatus.Rejected),
            StockValue = byStatus.Where(x => x.Status is CarStatus.Available or CarStatus.Reserved).Sum(x => x.Value),
            SalesValue = byStatus.Where(x => x.Status == CarStatus.Sold).Sum(x => x.Sold),
            SoldThisMonth = await cars.CountAsync(c => c.Status == CarStatus.Sold && c.SoldAt >= monthStart),
            Customers = me.IsOwner ? await db.CustomerUsers().CountAsync() : null,
            TotalEnquiries = enquiryStats.Sum(s => s.Count),
            NewEnquiries = enquiryStats.Where(s => s.Key is EnquiryStatus.New or EnquiryStatus.FollowUp).Sum(s => s.Count),
            AddedMonthly = new ChartSeries(labels, months.Select(m => (decimal)(added.FirstOrDefault(a => a.Year == m.Year && a.Month == m.Month)?.Count ?? 0)).ToList()),
            SoldMonthly = new ChartSeries(labels, months.Select(m => (decimal)(sold.FirstOrDefault(a => a.Year == m.Year && a.Month == m.Month)?.Count ?? 0)).ToList()),
            ValueMonthly = new ChartSeries(labels, months.Select(m => sold.FirstOrDefault(a => a.Year == m.Year && a.Month == m.Month)?.Value ?? 0).ToList()),
            ByFuel = new ChartSeries(byFuel.OrderByDescending(x => x.Count).Select(x => x.Key.DisplayName()).ToList(), byFuel.OrderByDescending(x => x.Count).Select(x => (decimal)x.Count).ToList()),
            ByBody = new ChartSeries(byBody.OrderByDescending(x => x.Count).Select(x => x.Key.DisplayName()).ToList(), byBody.OrderByDescending(x => x.Count).Select(x => (decimal)x.Count).ToList()),
            EnquiryByStatus = new ChartSeries(statuses.Select(s => s.DisplayName()).ToList(),
                statuses.Select(s => (decimal)(enquiryStats.FirstOrDefault(x => x.Key == s)?.Count ?? 0)).ToList()),
            RecentlyAdded = await cars.Include(c => c.Photos).OrderByDescending(c => c.CreatedAt).Take(6).ToListAsync(),
            RecentlySold = await cars.Include(c => c.Photos).Where(c => c.Status == CarStatus.Sold).OrderByDescending(c => c.SoldAt).Take(6).ToListAsync(),
            RecentEnquiries = await enquiries.OrderByDescending(e => e.CreatedAt).Take(6).ToListAsync(),
        };
    }
}

public record ChartSeries(IReadOnlyList<string> Labels, IReadOnlyList<decimal> Values);

public class DashboardData
{
    public int InStock { get; init; }
    public int Available { get; init; }
    public int Reserved { get; init; }
    public int Sold { get; init; }
    public int NotLive { get; init; }
    public int SoldThisMonth { get; init; }
    public decimal StockValue { get; init; }
    public decimal SalesValue { get; init; }
    public int? Customers { get; init; }
    public int TotalEnquiries { get; init; }
    public int NewEnquiries { get; init; }
    public required ChartSeries AddedMonthly { get; init; }
    public required ChartSeries SoldMonthly { get; init; }
    public required ChartSeries ValueMonthly { get; init; }
    public required ChartSeries ByFuel { get; init; }
    public required ChartSeries ByBody { get; init; }
    public required ChartSeries EnquiryByStatus { get; init; }
    public List<Car> RecentlyAdded { get; init; } = [];
    public List<Car> RecentlySold { get; init; } = [];
    public List<Enquiry> RecentEnquiries { get; init; } = [];
}
