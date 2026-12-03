using System.Security.Claims;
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
    public const string SellerClaim = AppClaimsPrincipalFactory.SellerClaim;

    private ClaimsPrincipal? Principal => http.HttpContext?.User;

    public bool IsMarketplace => marketplace.Value.Enabled;

    public int? UserId => int.TryParse(Principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    /// <summary>Signed in as an administrator or staff (not a customer).</summary>
    public bool IsStaff => Principal?.IsInRole(AppRoles.Admin) == true || Principal?.IsInRole(AppRoles.Staff) == true;

    /// <summary>The dealer / private seller this login belongs to; null for the site owner.</summary>
    public int? SellerId =>
        int.TryParse(Principal?.FindFirstValue(SellerClaim), out var id) ? id : null;

    /// <summary>Site owner or owner's staff: sees and manages everything.</summary>
    public bool IsOwner => IsStaff && SellerId is null;

    /// <summary>
    /// Administrator (not staff) of their account: manages logins, deletes cars and customers,
    /// deactivates customers, edits reviews and website settings, and sees sales figures.
    /// </summary>
    public bool IsAdmin => Principal?.IsInRole(AppRoles.Admin) == true;

    /// <summary>Administrator of the site itself (not of a dealer or private seller).</summary>
    public bool IsOwnerAdmin => IsOwner && IsAdmin;

    public string DisplayName =>
        Principal?.FindFirstValue(AppClaimsPrincipalFactory.DisplayNameClaim) ?? Principal?.Identity?.Name ?? "Admin";

    public IQueryable<Car> Cars(AppDbContext db) =>
        IsOwner ? db.Cars : db.Cars.Where(c => c.SellerId == SellerId);

    public IQueryable<Enquiry> Enquiries(AppDbContext db) =>
        IsOwner ? db.Enquiries : db.Enquiries.Where(e => e.SellerId == SellerId);

    /// <summary>The admin logins this person may see and manage: the site's own, or their seller's.</summary>
    public IQueryable<ApplicationUser> Logins(AppDbContext db) =>
        IsOwner ? db.StaffUsers().Where(u => u.SellerId == null) : db.StaffUsers().Where(u => u.SellerId == SellerId);

    public Task<Seller?> SellerAsync(AppDbContext db) =>
        SellerId is int id ? db.Sellers.FirstOrDefaultAsync(s => s.Id == id) : Task.FromResult<Seller?>(null);
}

/// <summary>The signed-in customer for this request, if any (customers have the Customer role).</summary>
public class CurrentCustomer(IHttpContextAccessor http, AppDbContext db)
{
    private HashSet<int>? _saved;

    private ClaimsPrincipal? Principal => http.HttpContext?.User;

    public bool IsSignedIn => Principal?.IsInRole(AppRoles.Customer) == true;

    public int? Id => IsSignedIn && int.TryParse(Principal!.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    public string? Name => IsSignedIn ? Principal!.FindFirstValue(AppClaimsPrincipalFactory.DisplayNameClaim) : null;

    // Async versions kept for the views and controllers that already use them.
    public Task<int?> IdAsync() => Task.FromResult(Id);
    public Task<string?> NameAsync() => Task.FromResult(Name);

    /// <summary>Ids of the cars this customer has saved (empty when not signed in as a customer). Loaded once per request.</summary>
    public async Task<HashSet<int>> SavedCarIdsAsync()
    {
        if (_saved is not null)
            return _saved;
        _saved = Id is int id
            ? (await db.SavedCars.AsNoTracking().Where(s => s.CustomerId == id).Select(s => s.CarId).ToListAsync()).ToHashSet()
            : [];
        return _saved;
    }
}
