using System.ComponentModel.DataAnnotations;

namespace CarDealer.Web.Models;

/// <summary>Marketplace: a dealer or private person who lists cars on the site.</summary>
public class Seller
{
    public int Id { get; set; }

    public SellerType Type { get; set; } = SellerType.Dealer;
    public SellerStatus Status { get; set; } = SellerStatus.Pending;

    [Required, StringLength(120)]
    [Display(Name = "Business name")]
    public string Name { get; set; } = "";

    /// <summary>Used in the dealer page address, e.g. /dealers/smith-motors.</summary>
    [Required, StringLength(140)]
    public string Slug { get; set; } = "";

    /// <summary>Where buyers' enquiries are sent. Never shown on the site.</summary>
    [Required, EmailAddress, StringLength(256)]
    [Display(Name = "Email for enquiries")]
    public string Email { get; set; } = "";

    [Phone, StringLength(30)]
    public string? Phone { get; set; }

    /// <summary>Private sellers can choose not to show their number.</summary>
    [Display(Name = "Show my phone number on adverts")]
    public bool ShowPhone { get; set; } = true;

    [StringLength(30)]
    public string? WhatsApp { get; set; }

    [StringLength(300)]
    public string? Address { get; set; }

    [StringLength(10)]
    public string? Postcode { get; set; }

    [StringLength(300)]
    [Display(Name = "Opening hours")]
    public string? OpeningHours { get; set; }

    [StringLength(1000)]
    [Display(Name = "About us")]
    public string? About { get; set; }

    [StringLength(200), Url]
    public string? Website { get; set; }

    /// <summary>File in wwwroot/uploads/sellers/.</summary>
    [StringLength(200)]
    public string? LogoFileName { get; set; }

    /// <summary>Percentage of the sale price charged when a car sells.</summary>
    [Range(0, 100)]
    [Display(Name = "Commission %")]
    public decimal CommissionPercent { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ApprovedAt { get; set; }

    public List<Car> Cars { get; set; } = [];

    // ---- Display helpers ----

    public bool IsDealer => Type == SellerType.Dealer;

    public string? LogoUrl => LogoFileName is null ? null : "/uploads/sellers/" + LogoFileName;

    public IReadOnlyList<string> AddressLines => Lines(Address);
    public IReadOnlyList<string> HoursLines => Lines(OpeningHours);

    /// <summary>"BL3" from "BL3 4AB": the area private sellers are shown in, without their exact address.</summary>
    public string? PostcodeArea
    {
        get
        {
            var p = (Postcode ?? "").Trim().ToUpperInvariant();
            if (p.Length == 0) return null;
            var space = p.IndexOf(' ');
            return space > 0 ? p[..space] : p.Length > 3 ? p[..^3] : p;
        }
    }

    public string PhoneLink => new((Phone ?? "").Where(c => char.IsDigit(c) || c == '+').ToArray());

    public string? DirectionsUrl => !IsDealer || AddressLines.Count == 0 ? null
        : "https://www.google.com/maps/search/?api=1&query=" +
          Uri.EscapeDataString(Name + ", " + string.Join(", ", AddressLines) + (Postcode is null ? "" : ", " + Postcode));

    public string? WhatsAppLink(string? message = null) =>
        new DealerOptions { WhatsApp = WhatsApp }.WhatsAppLink(message);

    public static string MakeSlug(string name) => Car.Slugify(name);

    private static IReadOnlyList<string> Lines(string? value) =>
        (value ?? "").Replace("\\n", "\n").Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}

/// <summary>Form for a dealer's or private seller's own details.</summary>
public class SellerProfileForm
{
    [Required, StringLength(120)]
    [Display(Name = "Name shown on the site")]
    public string Name { get; set; } = "";

    [Required, EmailAddress, StringLength(256)]
    [Display(Name = "Email for enquiries")]
    public string Email { get; set; } = "";

    [Phone, StringLength(30)]
    public string? Phone { get; set; }

    [Display(Name = "Show my phone number on adverts")]
    public bool ShowPhone { get; set; } = true;

    [StringLength(30)]
    public string? WhatsApp { get; set; }

    [StringLength(300)]
    public string? Address { get; set; }

    [Required, StringLength(10)]
    public string Postcode { get; set; } = "";

    [StringLength(300)]
    [Display(Name = "Opening hours")]
    public string? OpeningHours { get; set; }

    [StringLength(1000)]
    [Display(Name = "About us")]
    public string? About { get; set; }

    [StringLength(200), Url]
    public string? Website { get; set; }
}

/// <summary>Sign-up form for private sellers ("Sell your car") and dealers ("List your dealership").</summary>
public class SellerSignupForm
{
    public SellerType Type { get; set; }

    [Required(ErrorMessage = "Please enter a name."), StringLength(120)]
    public string Name { get; set; } = "";

    [Required(ErrorMessage = "Please enter your email."), EmailAddress, StringLength(256)]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Please enter a phone number."), Phone, StringLength(30)]
    public string Phone { get; set; } = "";

    [Required(ErrorMessage = "Please enter your postcode."), StringLength(10)]
    public string Postcode { get; set; } = "";

    [StringLength(300)]
    public string? Address { get; set; }

    [StringLength(200), Url]
    public string? Website { get; set; }

    [Required, DataType(DataType.Password)]
    [StringLength(200, MinimumLength = 12, ErrorMessage = "Use at least 12 characters.")]
    public string Password { get; set; } = "";

    [Range(typeof(bool), "true", "true", ErrorMessage = "Please accept the terms to continue.")]
    [Display(Name = "I agree to the terms")]
    public bool AcceptTerms { get; set; }

    /// <summary>Hidden honeypot field.</summary>
    public string? Website2 { get; set; }
}
