using System.Security.Claims;
using CarDealer.Web.Data;
using CarDealer.Web.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CarDealer.Web.Services;

/// <summary>Admin login cookies: creating them, and checking on each request that the login still exists.</summary>
public static class AdminSession
{
    public const string StampClaim = "cardealer:stamp";
    public const int MinPasswordLength = 12;

    public static readonly PasswordHasher<AdminUser> Hasher = new();

    public static ClaimsPrincipal CreatePrincipal(AdminUser user)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Email),
            new(ClaimTypes.Role, "Admin"),
            new(StampClaim, user.SecurityStamp),
        };
        if (user.SellerId is int sellerId)
            claims.Add(new Claim(CurrentUser.SellerClaim, sellerId.ToString()));
        return new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));
    }

    public static int? UserId(ClaimsPrincipal principal) =>
        int.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    public static void SetPassword(AdminUser user, string password)
    {
        user.PasswordHash = Hasher.HashPassword(user, password);
        user.SecurityStamp = Guid.NewGuid().ToString("N"); // signs out other sessions
    }

    /// <summary>
    /// Runs for every request that has an admin cookie. A login that was removed, or whose password
    /// changed since the cookie was issued, is signed out straight away. So is anyone whose
    /// dealer account has been suspended.
    /// </summary>
    public static async Task ValidateAsync(CookieValidatePrincipalContext context)
    {
        var principal = context.Principal;
        var stamp = principal?.FindFirstValue(StampClaim);
        var valid = false;

        if (principal is not null && UserId(principal) is int id && stamp is not null)
        {
            var sellerId = int.TryParse(principal.FindFirstValue(CurrentUser.SellerClaim), out var s) ? s : (int?)null;
            var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
            valid = await db.AdminUsers.AsNoTracking().AnyAsync(u =>
                u.Id == id && u.SecurityStamp == stamp && u.SellerId == sellerId &&
                (u.Seller == null || u.Seller.Status != SellerStatus.Suspended));
        }

        if (!valid)
        {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        }
    }
}
