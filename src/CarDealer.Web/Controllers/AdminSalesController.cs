using System.Globalization;
using CarDealer.Web.Data;
using CarDealer.Web.Models;
using CarDealer.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CarDealer.Web.Controllers;

/// <summary>
/// Sales and commission. The owner sees every seller's sales for a month and marks commission as paid;
/// a dealer or private seller sees their own sales and what they owe.
/// </summary>
[Authorize(Roles = AppRoles.AdminOrStaff)]
[Route("admin/sales")]
public class AdminSalesController(AppDbContext db, CurrentUser me) : Controller
{
    public record SellerTotal(int? SellerId, string SellerName, int Count, decimal Sales, decimal Commission, decimal Unpaid);

    public class SalesViewModel
    {
        public DateTime Month { get; init; }
        public required IReadOnlyList<Car> Sales { get; init; }
        public required IReadOnlyList<SellerTotal> Totals { get; init; }
        public decimal TotalSales => Totals.Sum(t => t.Sales);
        public decimal TotalCommission => Totals.Sum(t => t.Commission);
        public decimal TotalUnpaid => Totals.Sum(t => t.Unpaid);
    }

    // GET /admin/sales?month=2026-11
    [HttpGet("")]
    public async Task<IActionResult> Index(string? month)
    {
        var start = DateTime.TryParseExact(month, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out var m)
            ? new DateTime(m.Year, m.Month, 1, 0, 0, 0, DateTimeKind.Utc)
            : new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var end = start.AddMonths(1);

        var sales = await me.Cars(db).AsNoTracking().Include(c => c.Seller)
            .Where(c => c.Status == CarStatus.Sold && c.SoldAt >= start && c.SoldAt < end)
            .OrderBy(c => c.SoldAt)
            .ToListAsync();

        var totals = sales
            .GroupBy(c => c.SellerId)
            .Select(g => new SellerTotal(
                g.Key,
                g.First().Seller?.Name ?? "Own stock",
                g.Count(),
                g.Sum(c => c.SoldPrice ?? c.Price),
                g.Sum(c => c.CommissionAmount ?? 0),
                g.Where(c => c.CommissionPaidAt is null).Sum(c => c.CommissionAmount ?? 0)))
            .OrderByDescending(t => t.Commission)
            .ToList();

        ViewData["IsOwner"] = me.IsOwner;
        return View(new SalesViewModel { Month = start, Sales = sales, Totals = totals });
    }

    /// <summary>Owner: mark the commission on one sale (or all of a seller's unpaid sales that month) as paid.</summary>
    [HttpPost("paid")]
    [OwnerOnly]
    public async Task<IActionResult> MarkPaid(int? carId, int? sellerId, string month, bool paid = true)
    {
        if (!DateTime.TryParseExact(month, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out var m))
            return BadRequest();
        var start = new DateTime(m.Year, m.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var end = start.AddMonths(1);

        var query = db.Cars.Where(c => c.Status == CarStatus.Sold && c.SoldAt >= start && c.SoldAt < end && c.CommissionAmount > 0);
        query = carId is int id ? query.Where(c => c.Id == id) : query.Where(c => c.SellerId == sellerId);

        var now = DateTime.UtcNow;
        var cars = await query.ToListAsync();
        foreach (var car in cars)
            car.CommissionPaidAt = paid ? car.CommissionPaidAt ?? now : null;
        await db.SaveChangesAsync();

        TempData["Message"] = paid ? $"Marked {cars.Count} sale(s) as paid." : "Marked as not paid.";
        return RedirectToAction(nameof(Index), new { month });
    }

    /// <summary>Spreadsheet of the month's sales, for invoicing.</summary>
    [HttpGet("export.csv")]
    public async Task<IActionResult> Export(string? month)
    {
        var start = DateTime.TryParseExact(month, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out var m)
            ? new DateTime(m.Year, m.Month, 1, 0, 0, 0, DateTimeKind.Utc)
            : new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var end = start.AddMonths(1);

        var sales = await me.Cars(db).AsNoTracking().Include(c => c.Seller)
            .Where(c => c.Status == CarStatus.Sold && c.SoldAt >= start && c.SoldAt < end)
            .OrderBy(c => c.Seller!.Name).ThenBy(c => c.SoldAt)
            .ToListAsync();

        var sb = new System.Text.StringBuilder("Date sold,Seller,Registration,Car,Sale price,Commission,Paid\n");
        foreach (var c in sales)
        {
            string?[] cells =
            [
                c.SoldAt?.ToString("yyyy-MM-dd"), c.Seller?.Name ?? "Own stock", c.Registration, c.Title,
                (c.SoldPrice ?? c.Price).ToString(CultureInfo.InvariantCulture),
                (c.CommissionAmount ?? 0).ToString(CultureInfo.InvariantCulture),
                c.CommissionPaidAt?.ToString("yyyy-MM-dd") ?? "",
            ];
            sb.AppendLine(string.Join(',', cells.Select(StockCsv.Escape)));
        }
        var bytes = System.Text.Encoding.UTF8.GetPreamble().Concat(System.Text.Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv", $"sales-{start:yyyy-MM}.csv");
    }
}
