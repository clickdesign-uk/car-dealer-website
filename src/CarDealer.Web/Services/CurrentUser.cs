using System.Security.Claims;
using CarDealer.Web.Data;
using CarDealer.Web.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CarDealer.Web.Services;

/// <summary>
/// Who is signed in to the admin, and what they may see.
/// The site owner (and their staff) see everything. On a marketplace, a dealer's staff or a
/// private seller only ever see their own cars, enquiries and logins.
/// </summary>
public class CurrentUser(IHttpContextAccessor http, IOptions<MarketplaceOptions> marketplace)
{
    public const string SellerClaim = "cardealer:seller";

    private ClaimsPrincipal? Principal => http.HttpContext?.User;

    public bool IsMarketplace => marketplace.Value.Enabled;

    public int? UserId => Principal is null ? null : AdminSession.UserId(Principal);

    /// <summary>The dealer / private seller this login belongs to; null for the site owner.</summary>
    public int? SellerId =>
        int.TryParse(Principal?.FindFirstValue(SellerClaim), out var id) ? id : null;

    /// <summary>Site owner or owner's staff: sees and manages everything.</summary>
    public bool IsOwner => Principal?.Identity?.IsAuthenticated == true && SellerId is null;

    public IQueryable<Car> Cars(AppDbContext db) =>
        IsOwner ? db.Cars : db.Cars.Where(c => c.SellerId == SellerId);

    public IQueryable<Enquiry> Enquiries(AppDbContext db) =>
        IsOwner ? db.Enquiries : db.Enquiries.Where(e => e.SellerId == SellerId);

    public IQueryable<AdminUser> Logins(AppDbContext db) =>
        IsOwner ? db.AdminUsers.Where(u => u.SellerId == null) : db.AdminUsers.Where(u => u.SellerId == SellerId);

    public Task<Seller?> SellerAsync(AppDbContext db) =>
        SellerId is int id ? db.Sellers.FirstOrDefaultAsync(s => s.Id == id) : Task.FromResult<Seller?>(null);
}
