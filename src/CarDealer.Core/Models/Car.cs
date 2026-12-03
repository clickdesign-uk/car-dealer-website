using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text;

namespace CarDealer.Core.Models;

public class Car
{
    private static readonly CultureInfo UkCulture = CultureInfo.GetCultureInfo("en-GB");

    public int Id { get; set; }

    /// <summary>UK registration, stored upper case without spaces (e.g. AB19CDE). Not shown publicly.</summary>
    [StringLength(10)]
    public string? Registration { get; set; }

    [Required, StringLength(50)]
    public string Make { get; set; } = "";

    [Required, StringLength(50)]
    public string Model { get; set; } = "";

    /// <summary>Trim / engine, e.g. "1.5 TSI Life".</summary>
    [StringLength(100)]
    public string? Variant { get; set; }

    [Range(1950, 2100)]
    public int Year { get; set; }

    [Range(0, 10_000_000)]
    public decimal Price { get; set; }

    [Range(0, 1_000_000)]
    public int Mileage { get; set; }

    public FuelType FuelType { get; set; }
    public Transmission Transmission { get; set; }
    public BodyType BodyType { get; set; }

    [StringLength(30)]
    public string? Colour { get; set; }

    [Range(0, 10_000)]
    public int? EngineSizeCc { get; set; }

    [Range(1, 9)]
    public int? Doors { get; set; }

    [Range(1, 9)]
    public int? Seats { get; set; }

    [Range(0, 50)]
    public int? PreviousOwners { get; set; }

    public bool UlezCompliant { get; set; }

    public string? Description { get; set; }

    public CarStatus Status { get; set; } = CarStatus.Available;

    /// <summary>Off = deactivated: kept in the admin with its status, but not shown anywhere on the website.</summary>
    public bool IsActive { get; set; } = true;

    /// <summary>Featured cars are listed first.</summary>
    public bool Featured { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>Who added / last changed the car in the admin (login email or name).</summary>
    [StringLength(256)]
    public string? CreatedBy { get; set; }
    [StringLength(256)]
    public string? UpdatedBy { get; set; }

    public List<CarPhoto> Photos { get; set; } = [];

    /// <summary>Equipment ticked in the admin.</summary>
    public List<CarFeature> Features { get; set; } = [];

    // ---- Marketplace ----

    /// <summary>Who's selling it. Empty = the site owner (and always empty on single-dealer sites).</summary>
    /// <summary>Example car added by the sample data (beta preview / demo). Never shown as for sale.</summary>
    public bool IsSample { get; set; }

    public int? SellerId { get; set; }
    public Seller? Seller { get; set; }

    /// <summary>The owner's note when an advert needs changes.</summary>
    [StringLength(500)]
    public string? ReviewNote { get; set; }

    public DateTime? SoldAt { get; set; }
    public decimal? SoldPrice { get; set; }

    /// <summary>Commission owed on the sale, worked out when it's marked sold.</summary>
    public decimal? CommissionAmount { get; set; }
    public DateTime? CommissionPaidAt { get; set; }

    // ---- Display helpers (not stored in the database) ----

    public string Title => string.Join(' ', new[] { Year.ToString(), Make, Model, Variant }
        .Where(s => !string.IsNullOrWhiteSpace(s))).Trim();

    public string Slug => Slugify(Title);

    public string PriceText => Price.ToString(Price % 1 == 0 ? "C0" : "C2", UkCulture);

    public string MileageText => Mileage.ToString("N0", UkCulture) + " miles";

    public string? EngineText => EngineSizeCc is int cc && cc > 0
        ? (cc / 1000.0).ToString("0.0", CultureInfo.InvariantCulture) + "L"
        : null;

    public static string NormaliseRegistration(string? reg) =>
        new string((reg ?? "").Where(char.IsAsciiLetterOrDigit).ToArray()).ToUpperInvariant();

    public static string Slugify(string text)
    {
        var sb = new StringBuilder(text.Length);
        var lastWasDash = false;
        foreach (var ch in text.ToLowerInvariant())
        {
            if (char.IsAsciiLetterOrDigit(ch))
            {
                sb.Append(ch);
                lastWasDash = false;
            }
            else if (!lastWasDash && sb.Length > 0)
            {
                sb.Append('-');
                lastWasDash = true;
            }
        }
        return sb.ToString().TrimEnd('-');
    }
}
