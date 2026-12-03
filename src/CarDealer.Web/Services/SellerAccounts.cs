using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CarDealer.Web.Services;

/// <summary>Creating sellers (with their first login) and keeping dealer page addresses unique.</summary>
public static class SellerAccounts
{
    public static async Task<string> UniqueSlugAsync(AppDbContext db, string name, int? exceptId = null)
    {
        var baseSlug = Seller.MakeSlug(name);
        if (baseSlug.Length == 0)
            baseSlug = "seller";
        if (baseSlug.Length > 120)
            baseSlug = baseSlug[..120].TrimEnd('-');

        var slug = baseSlug;
        for (var n = 2; await db.Sellers.AnyAsync(s => s.Slug == slug && s.Id != exceptId); n++)
            slug = $"{baseSlug}-{n}";
        return slug;
    }

    /// <summary>
    /// Adds a seller and an administrator login for them (they can add their own staff later).
    /// Returns null if the email already has a login, or the password isn't accepted.
    /// </summary>
    public static async Task<(Seller Seller, ApplicationUser Login)?> CreateAsync(
        AppDbContext db, UserManager<ApplicationUser> users, SellerType type, SellerStatus status, string name, string email, string password,
        string? phone, string? postcode, string? address, string? website, decimal commissionPercent)
    {
        email = email.Trim().ToLowerInvariant();
        if (await users.FindByEmailAsync(email) is not null)
            return null;

        var seller = new Seller
        {
            Type = type,
            Status = status,
            Name = name.Trim(),
            Slug = await UniqueSlugAsync(db, name),
            Email = email,
            Phone = Blank(phone),
            ShowPhone = type == SellerType.Dealer,
            Postcode = Blank(postcode)?.ToUpperInvariant(),
            Address = Blank(address),
            Website = Blank(website),
            CommissionPercent = commissionPercent,
            ApprovedAt = status == SellerStatus.Approved ? DateTime.UtcNow : null,
        };
        db.Sellers.Add(seller);
        await db.SaveChangesAsync();

        var login = new ApplicationUser
        {
            UserName = email, Email = email, EmailConfirmed = true, FullName = name.Trim(),
            PhoneNumber = Blank(phone), SellerId = seller.Id,
        };
        var created = await users.CreateAsync(login, password);
        if (!created.Succeeded)
        {
            db.Sellers.Remove(seller);
            await db.SaveChangesAsync();
            return null;
        }
        await users.AddToRoleAsync(login, AppRoles.Admin);
        return (seller, login);
    }

    public static string? Blank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
