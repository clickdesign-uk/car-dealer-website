using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace CarDealer.Core.Models;

/// <summary>
/// Everyone who can sign in (ASP.NET Core Identity): the dealer's administrators and staff, marketplace sellers'
/// logins, and customers. What they can do comes from their role (see <see cref="AppRoles"/>).
/// </summary>
public class ApplicationUser : IdentityUser<int>
{
    [StringLength(100)]
    public string FullName { get; set; } = "";

    [StringLength(30)]
    public string? WhatsApp { get; set; }

    [StringLength(200)]
    public string? Address { get; set; }

    [StringLength(80)]
    public string? City { get; set; }

    [StringLength(10)]
    public string? Postcode { get; set; }

    /// <summary>Deactivated accounts are signed out and can't sign in.</summary>
    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? LastLoginAt { get; set; }

    /// <summary>Marketplace: the dealer or private seller this login belongs to. Empty = the site itself.</summary>
    public int? SellerId { get; set; }
    public Seller? Seller { get; set; }

    /// <summary>Customers: cars they've saved.</summary>
    public List<SavedCar> SavedCars { get; set; } = [];

    /// <summary>Customers: enquiries sent while signed in.</summary>
    public List<Enquiry> Enquiries { get; set; } = [];

    public string DisplayName => string.IsNullOrWhiteSpace(FullName) ? Email ?? UserName ?? "" : FullName;

    public string Initial => DisplayName.Length == 0 ? "?" : DisplayName.Trim()[..1].ToUpperInvariant();
}

/// <summary>The roles a login can have.</summary>
public static class AppRoles
{
    /// <summary>Full access to the admin: also manages logins, deletes, deactivates customers, settings, reviews and sees sales.</summary>
    public const string Admin = "Admin";

    /// <summary>Day-to-day admin work: cars, photos, enquiries, features.</summary>
    public const string Staff = "Staff";

    /// <summary>A member of the public: saved cars and their own enquiries.</summary>
    public const string Customer = "Customer";

    /// <summary>For [Authorize(Roles = ...)]: anyone who may use the admin.</summary>
    public const string AdminOrStaff = Admin + "," + Staff;

    public static readonly string[] All = [Admin, Staff, Customer];

    public const int MinStaffPasswordLength = 8;
    public const int MinCustomerPasswordLength = 8;
}

/// <summary>A car a customer has saved ("favourite").</summary>
public class SavedCar
{
    public int CustomerId { get; set; }
    public ApplicationUser? Customer { get; set; }

    public int CarId { get; set; }
    public Car? Car { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
