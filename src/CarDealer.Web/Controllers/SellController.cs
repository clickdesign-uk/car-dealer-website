using CarDealer.Web.Data;
using CarDealer.Web.Models;
using CarDealer.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace CarDealer.Web.Controllers;

/// <summary>Marketplace: "Sell your car" (private sellers) and "List your dealership" (dealer applications).</summary>
public class SellController(
    AppDbContext db,
    EmailSender email,
    SiteUrl siteUrl,
    IOptions<MarketplaceOptions> marketplace,
    IOptions<DealerOptions> dealer,
    UserManager<ApplicationUser> users,
    SignInManager<ApplicationUser> signIn,
    ILogger<SellController> logger) : Controller
{
    // GET /sell - how it works, then sign up
    [HttpGet("/sell")]
    public IActionResult Index()
    {
        if (!marketplace.Value.Enabled || !marketplace.Value.PrivateSellers)
            return NotFound();
        return View(new SellerSignupForm { Type = SellerType.Private });
    }

    // GET /join - dealers apply to list their stock
    [HttpGet("/join")]
    public IActionResult Join()
    {
        if (!marketplace.Value.Enabled || !marketplace.Value.DealerSignup)
            return NotFound();
        return View(new SellerSignupForm { Type = SellerType.Dealer });
    }

    [HttpPost("/sell")]
    [EnableRateLimiting("enquiry")]
    public Task<IActionResult> Index(SellerSignupForm form) => SignUpAsync(form, SellerType.Private, nameof(Index));

    [HttpPost("/join")]
    [EnableRateLimiting("enquiry")]
    public Task<IActionResult> Join(SellerSignupForm form) => SignUpAsync(form, SellerType.Dealer, nameof(Join));

    private async Task<IActionResult> SignUpAsync(SellerSignupForm form, SellerType type, string view)
    {
        var o = marketplace.Value;
        if (!o.Enabled || (type == SellerType.Private ? !o.PrivateSellers : !o.DealerSignup))
            return NotFound();
        if (!string.IsNullOrEmpty(form.Website2))
            return Redirect("/"); // spam bot

        form.Type = type;
        if (!ModelState.IsValid)
            return View(view, form);

        // Private sellers can start straight away (each advert is checked); dealers wait for approval.
        var status = type == SellerType.Private ? SellerStatus.Approved : SellerStatus.Pending;
        var commission = type == SellerType.Private ? o.PrivateCommissionPercent : o.DealerCommissionPercent;
        var created = await SellerAccounts.CreateAsync(db, users, type, status, form.Name, form.Email, form.Password,
            form.Phone, form.Postcode, type == SellerType.Dealer ? form.Address : null,
            type == SellerType.Dealer ? form.Website : null, commission);
        if (created is null)
        {
            ModelState.AddModelError(nameof(form.Email), "You already have an account with this email. Please sign in instead.");
            return View(view, form);
        }

        var (seller, login) = created.Value;
        logger.LogInformation("New {Type} seller {SellerId} signed up", type, seller.Id);

        if (type == SellerType.Dealer && !string.IsNullOrWhiteSpace(dealer.Value.Email))
        {
            await email.TrySendAsync(dealer.Value.Email, $"New dealer application: {seller.Name}",
                $"{seller.Name} ({seller.Email}, {seller.Phone}) has applied to list on {dealer.Value.Name}.\n\n" +
                $"Review it here: {siteUrl.Absolute(Request, $"/admin/sellers/{seller.Id}")}\n", replyTo: seller.Email);
        }

        await signIn.SignInAsync(login, isPersistent: false);
        TempData["Message"] = type == SellerType.Private
            ? "Welcome! Start with your registration and press \"Look up\" - we'll fill in most of the details."
            : "Thanks for applying! Add your cars and details now - they'll go live as soon as we approve your account.";
        return Redirect(type == SellerType.Private ? "/admin/cars/new" : "/admin/profile");
    }
}
