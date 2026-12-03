using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace CarDealer.Web.Services;

/// <summary>Adds the display name and (for marketplace sellers) the seller id to the sign-in cookie.</summary>
public class AppClaimsPrincipalFactory(
    UserManager<ApplicationUser> users,
    RoleManager<IdentityRole<int>> roles,
    IOptions<IdentityOptions> options)
    : UserClaimsPrincipalFactory<ApplicationUser, IdentityRole<int>>(users, roles, options)
{
    public const string DisplayNameClaim = "cardealer:name";
    public const string SellerClaim = "cardealer:seller";

    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(ApplicationUser user)
    {
        var identity = await base.GenerateClaimsAsync(user);
        identity.AddClaim(new Claim(DisplayNameClaim, user.DisplayName));
        if (user.SellerId is int sellerId)
            identity.AddClaim(new Claim(SellerClaim, sellerId.ToString()));
        return identity;
    }
}

/// <summary>
/// Runs on every request with a sign-in cookie. Identity's security stamp check signs people out when their
/// password changes or the login is deleted, and refreshes their roles and name. On top of that, deactivated
/// accounts and suspended marketplace sellers are signed out straight away.
/// </summary>
public static class SignInCheck
{
    public static async Task ValidateAsync(Microsoft.AspNetCore.Authentication.Cookies.CookieValidatePrincipalContext context)
    {
        await SecurityStampValidator.ValidatePrincipalAsync(context);
        if (context.Principal?.Identity?.IsAuthenticated != true)
            return;

        var users = context.HttpContext.RequestServices.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await users.GetUserAsync(context.Principal);
        var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
        var suspended = user?.SellerId is int sellerId &&
                        db.Sellers.Any(s => s.Id == sellerId && s.Status == SellerStatus.Suspended);
        if (user is null || !user.IsActive || suspended)
        {
            context.RejectPrincipal();
            await context.HttpContext.RequestServices.GetRequiredService<SignInManager<ApplicationUser>>().SignOutAsync();
        }
    }
}
