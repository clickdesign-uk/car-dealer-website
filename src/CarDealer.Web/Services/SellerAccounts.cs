using CarDealer.Web.Data;
using CarDealer.Web.Models;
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

    /// <summary>Adds a seller and a login for them. Returns null if the email already has a login.</summary>
    public static async Task<(Seller Seller, AdminUser Login)?> CreateAsync(
        AppDbContext db, SellerType type, SellerStatus status, string name, string email, string password,
        string? phone, string? postcode, string? address, string? website, decimal commissionPercent)
    {
        email = email.Trim().ToLowerInvariant();
        if (await db.AdminUsers.AnyAsync(u => u.Email == email))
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

        var login = new AdminUser { Email = email, Seller = seller };
        AdminSession.SetPassword(login, password);
        db.AdminUsers.Add(login);

        await db.SaveChangesAsync();
        return (seller, login);
    }

    public static string? Blank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
