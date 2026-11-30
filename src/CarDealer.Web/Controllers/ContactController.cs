using System.Text;
using CarDealer.Web.Data;
using CarDealer.Web.Models;
using CarDealer.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CarDealer.Web.Controllers;

[Route("contact")]
public class ContactController(
    AppDbContext db,
    EmailSender email,
    SiteUrl siteUrl,
    IOptions<DealerOptions> dealer,
    ILogger<ContactController> logger) : Controller
{
    // GET /contact  or  /contact?carId=5
    [HttpGet("")]
    public async Task<IActionResult> Index(int? carId)
    {
        var form = new EnquiryForm();
        if (carId is int id)
        {
            var car = await FindListedCarAsync(id);
            if (car is not null)
            {
                form.CarId = car.Id;
                form.Message = $"Hi, I'm interested in the {car.Title} ({car.PriceText}). Is it still available?";
                ViewData["Car"] = car;
            }
        }
        return View(form);
    }

    [HttpPost("")]
    [EnableRateLimiting("enquiry")]
    public async Task<IActionResult> Index(EnquiryForm form, CancellationToken ct)
    {
        Car? car = form.CarId is int id ? await FindListedCarAsync(id) : null;

        // Who gets it: the car's seller, a dealer messaged from their page, or the site owner.
        var seller = car?.Seller;
        if (seller is null && car is null && form.SellerId is int sid)
            seller = await db.Sellers.AsNoTracking().FirstOrDefaultAsync(s => s.Id == sid && s.Status == SellerStatus.Approved, ct);

        // Bots fill in the hidden field: pretend it worked and store nothing.
        if (!string.IsNullOrEmpty(form.Website))
            return RedirectToAction(nameof(Thanks));

        if (!ModelState.IsValid)
        {
            ViewData["Car"] = car;
            return View(form);
        }

        var enquiry = new Enquiry
        {
            CarId = car?.Id,
            CarTitle = car?.Title,
            SellerId = seller?.Id,
            Name = form.Name.Trim(),
            Email = form.Email.Trim(),
            Phone = string.IsNullOrWhiteSpace(form.Phone) ? null : form.Phone.Trim(),
            Message = form.Message.Trim(),
        };
        db.Enquiries.Add(enquiry);
        await db.SaveChangesAsync(ct);

        var to = seller?.Email ?? dealer.Value.Email;
        if (!string.IsNullOrWhiteSpace(to))
        {
            var subject = car is null ? $"New enquiry from {enquiry.Name}" : $"Enquiry: {car.Title}";
            enquiry.EmailSent = await email.TrySendAsync(to, subject, BuildEmail(enquiry, car), replyTo: enquiry.Email, ct);
            await db.SaveChangesAsync(ct);
        }

        logger.LogInformation("Enquiry {EnquiryId} received (car {CarId})", enquiry.Id, enquiry.CarId);
        return RedirectToAction(nameof(Thanks));
    }

    [HttpGet("thanks")]
    public IActionResult Thanks() => View();

    private Task<Car?> FindListedCarAsync(int id) =>
        db.Cars.AsNoTracking().Include(c => c.Seller).FirstOrDefaultAsync(c => c.Id == id &&
            (c.Status == CarStatus.Available || c.Status == CarStatus.Reserved || c.Status == CarStatus.Sold) &&
            (c.SellerId == null || c.Seller!.Status == SellerStatus.Approved));

    private string BuildEmail(Enquiry e, Car? car)
    {
        var baseUrl = siteUrl.Base(Request);
        var sb = new StringBuilder();
        sb.AppendLine($"You have a new enquiry from {dealer.Value.Name}.").AppendLine();
        if (car is not null)
        {
            sb.AppendLine($"Car:   {car.Title} - {car.PriceText}");
            sb.AppendLine($"Link:  {baseUrl}/cars/{car.Id}/{car.Slug}").AppendLine();
        }
        sb.AppendLine($"Name:  {e.Name}");
        sb.AppendLine($"Email: {e.Email}");
        if (e.Phone is not null)
            sb.AppendLine($"Phone: {e.Phone}");
        sb.AppendLine().AppendLine(e.Message).AppendLine();
        sb.AppendLine("Reply to this email to answer the buyer directly.");
        sb.AppendLine($"All enquiries: {baseUrl}/admin/enquiries");
        return sb.ToString();
    }
}
