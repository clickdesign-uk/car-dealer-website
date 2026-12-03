using CarDealer.Web.Data;
using CarDealer.Web.Models;
using CarDealer.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CarDealer.Web.Controllers;

/// <summary>Marketplace owner: private sellers' adverts waiting to go live.</summary>
[Authorize(Roles = AppRoles.AdminOrStaff), OwnerOnly]
[Route("admin/review")]
public class AdminReviewController(
    AppDbContext db,
    EmailSender email,
    SiteUrl siteUrl,
    IOptions<DealerOptions> dealer,
    ILogger<AdminReviewController> logger) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var cars = await db.Cars.AsNoTracking()
            .Include(c => c.Photos).Include(c => c.Seller)
            .Where(c => c.Status == CarStatus.Pending)
            .OrderBy(c => c.UpdatedAt)
            .ToListAsync();
        return View(cars);
    }

    [HttpPost("{id:int}/approve")]
    public async Task<IActionResult> Approve(int id)
    {
        var car = await db.Cars.Include(c => c.Seller).Include(c => c.Photos).FirstOrDefaultAsync(c => c.Id == id);
        if (car is null) return NotFound();

        car.Status = CarStatus.Available;
        car.ReviewNote = null;
        car.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        if (car.Seller is not null)
        {
            var link = siteUrl.Absolute(Request, $"/cars/{car.Id}/{car.Slug}");
            await email.TrySendAsync(car.Seller.Email, $"Your advert is live: {car.Title}",
                $"Your {car.Title} is now live on {dealer.Value.Name}:\n{link}\n\n" +
                "Buyers' messages will be emailed to you. Good luck with the sale!\n");
        }
        logger.LogInformation("Advert {CarId} approved", id);
        TempData["Message"] = $"{car.Title} is now live.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("{id:int}/reject")]
    public async Task<IActionResult> Reject(int id, string? note)
    {
        var car = await db.Cars.Include(c => c.Seller).FirstOrDefaultAsync(c => c.Id == id);
        if (car is null) return NotFound();
        if (string.IsNullOrWhiteSpace(note))
        {
            TempData["Error"] = "Tell the seller what needs changing.";
            return RedirectToAction(nameof(Index));
        }

        car.Status = CarStatus.Rejected;
        car.ReviewNote = note.Trim()[..Math.Min(500, note.Trim().Length)];
        car.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        if (car.Seller is not null)
        {
            await email.TrySendAsync(car.Seller.Email, $"Your advert needs a few changes: {car.Title}",
                $"Thanks for your advert for the {car.Title}. Before it can go live, please:\n\n{car.ReviewNote}\n\n" +
                $"Edit it here, then save to send it back to us: {siteUrl.Absolute(Request, $"/admin/cars/{car.Id}")}\n");
        }
        logger.LogInformation("Advert {CarId} sent back for changes", id);
        TempData["Message"] = $"{car.Title} sent back to the seller.";
        return RedirectToAction(nameof(Index));
    }
}
