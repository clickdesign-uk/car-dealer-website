using System.Text;
using CarDealer.Web.Data;
using CarDealer.Web.Models;
using CarDealer.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CarDealer.Web.Controllers;

[Authorize(Roles = AppRoles.AdminOrStaff)]
[Route("admin/import")]
public class AdminImportController(AppDbContext db, CurrentUser me, IOptions<DemoOptions> demo, ILogger<AdminImportController> logger) : Controller
{
    private const long MaxCsvBytes = 5 * 1024 * 1024;

    [HttpGet("")]
    public IActionResult Index() => View();

    [HttpGet("template.csv")]
    public IActionResult Template() =>
        File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(StockCsv.Template())).ToArray(),
            "text/csv", "stock-template.csv");

    [HttpGet("export.csv")]
    public async Task<IActionResult> Export()
    {
        var cars = await me.Cars(db).AsNoTracking().OrderBy(c => c.Make).ThenBy(c => c.Model).ToListAsync();
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(StockCsv.Export(cars))).ToArray();
        return File(bytes, "text/csv", $"stock-{DateTime.UtcNow:yyyy-MM-dd}.csv");
    }

    /// <summary>
    /// Adds new cars and updates existing ones (matched by registration). Photos are kept.
    /// Rows with errors are skipped and listed.
    /// </summary>
    [HttpPost("")]
    [RequestSizeLimit(MaxCsvBytes)]
    public async Task<IActionResult> Import(IFormFile? file)
    {
        if ((await me.SellerAsync(db))?.Type == SellerType.Private)
        {
            TempData["Error"] = "Please add your car with the \"Add a car\" form.";
            return RedirectToAction(nameof(Index));
        }
        if (file is null || file.Length == 0)
        {
            TempData["Error"] = "Choose a CSV file to import.";
            return RedirectToAction(nameof(Index));
        }
        if (file.Length > MaxCsvBytes)
        {
            TempData["Error"] = "The file is larger than 5 MB.";
            return RedirectToAction(nameof(Index));
        }

        string text;
        using (var reader = new StreamReader(file.OpenReadStream(), Encoding.UTF8, detectEncodingFromByteOrderMarks: true))
            text = await reader.ReadToEndAsync();

        var rows = StockCsv.Read(text);
        var errors = rows.Where(r => r.Errors.Count > 0)
                         .Select(r => $"Line {r.LineNumber}: {string.Join(" ", r.Errors)}").ToList();
        var good = rows.Where(r => r.Car is not null).Select(r => r.Car!).ToList();

        // Two rows with the same registration in one file: keep the last one.
        var regs = good.Where(c => c.Registration is not null).Select(c => c.Registration!).Distinct().ToList();
        // Only the site owner can feature cars or approve adverts.
        if (!me.IsOwner)
        {
            foreach (var c in good)
            {
                c.Featured = false;
                if (c.Status is CarStatus.Pending or CarStatus.Rejected)
                    c.Status = CarStatus.Draft;
            }
        }

        // Registrations already listed by someone else can't be imported.
        var takenElsewhere = me.IsOwner ? new List<string>() : await db.Cars
            .Where(c => c.Registration != null && regs.Contains(c.Registration) && c.SellerId != me.SellerId)
            .Select(c => c.Registration!).ToListAsync();
        if (takenElsewhere.Count > 0)
        {
            errors.AddRange(takenElsewhere.Select(r => $"{r}: already listed by another seller, skipped."));
            good = good.Where(c => c.Registration is null || !takenElsewhere.Contains(c.Registration)).ToList();
            regs = regs.Except(takenElsewhere).ToList();
        }

        var existing = await me.Cars(db).Where(c => c.Registration != null && regs.Contains(c.Registration))
                                    .ToDictionaryAsync(c => c.Registration!);

        var newCars = good.Count(c => c.Registration is null || !existing.ContainsKey(c.Registration));
        if (demo.Value.Enabled && await db.Cars.CountAsync() + newCars > demo.Value.MaxCars)
        {
            TempData["Error"] = $"The demo allows up to {demo.Value.MaxCars} cars, so this import was cancelled. Try a smaller file.";
            return RedirectToAction(nameof(Index));
        }

        int added = 0, updated = 0;
        var now = DateTime.UtcNow;
        foreach (var car in good)
        {
            if (car.Registration is not null && existing.TryGetValue(car.Registration, out var current))
            {
                CopyFields(car, current);
                current.UpdatedAt = now;
                updated++;
            }
            else
            {
                car.CreatedAt = car.UpdatedAt = now;
                car.SellerId = me.SellerId;
                db.Cars.Add(car);
                if (car.Registration is not null)
                    existing[car.Registration] = car;
                added++;
            }
        }
        await db.SaveChangesAsync();
        if (me.IsOwner)
            await CarCatalogue.AddMissingAsync(db, good);

        logger.LogInformation("CSV import by {User}: {Added} added, {Updated} updated, {Errors} rows with errors",
            User.Identity?.Name, added, updated, errors.Count);

        TempData["Message"] = $"Import finished: {added} added, {updated} updated" +
                              (errors.Count > 0 ? $", {errors.Count} skipped." : ".");
        if (errors.Count > 0)
            TempData["Error"] = string.Join("\n", errors.Take(50)) + (errors.Count > 50 ? $"\n...and {errors.Count - 50} more." : "");
        return RedirectToAction(nameof(Index));
    }

    private static void CopyFields(Car from, Car to)
    {
        to.Make = from.Make;
        to.Model = from.Model;
        to.Variant = from.Variant;
        to.Year = from.Year;
        to.Price = from.Price;
        to.Mileage = from.Mileage;
        to.FuelType = from.FuelType;
        to.Transmission = from.Transmission;
        to.BodyType = from.BodyType;
        to.Colour = from.Colour;
        to.EngineSizeCc = from.EngineSizeCc;
        to.Doors = from.Doors;
        to.Seats = from.Seats;
        to.PreviousOwners = from.PreviousOwners;
        to.UlezCompliant = from.UlezCompliant;
        to.Featured = from.Featured;
        to.Status = from.Status;
        to.Description = from.Description;
    }
}
