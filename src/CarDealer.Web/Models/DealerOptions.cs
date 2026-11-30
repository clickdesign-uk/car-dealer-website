namespace CarDealer.Web.Models;

/// <summary>Dealer details from the "Dealer" section of configuration.</summary>
public class DealerOptions
{
    private string? _address;
    private string? _openingHours;

    public string Name { get; set; } = "Car Dealer";
    public string? Phone { get; set; }
    public string? Email { get; set; }

    /// <summary>Shown on the contact page and in the footer. Use \n (or real line breaks) between lines.</summary>
    public string? Address { get => _address; set => _address = WithLineBreaks(value); }

    /// <summary>One line per day or range, e.g. "Mon-Fri: 9am-6pm\nSat: 9am-5pm\nSun: Closed".</summary>
    public string? OpeningHours { get => _openingHours; set => _openingHours = WithLineBreaks(value); }

    /// <summary>Short description for search results, e.g. "Quality used cars in Bolton".</summary>
    public string? Tagline { get; set; }

    /// <summary>
    /// Finance wording shown in the footer if you offer finance, e.g.
    /// "ABC Motors Ltd is authorised and regulated by the Financial Conduct Authority (FRN 123456)..."
    /// </summary>
    public string? FcaStatement { get; set; }

    /// <summary>WhatsApp number, e.g. "07700 900123". Shows WhatsApp buttons when set.</summary>
    public string? WhatsApp { get; set; }

    /// <summary>Optional Google Maps link. If empty, a link is made from the address.</summary>
    public string? MapUrl { get; set; }

    /// <summary>Optional logo address. Usually you upload the logo in the admin instead.</summary>
    public string? LogoUrl { get; set; }

    /// <summary>Main brand colour as a hex code, e.g. "#0b6efd". Empty = the default red.</summary>
    public string? PrimaryColour { get; set; }

    // ---- Helpers for the pages ----

    /// <summary>Phone number for tel: links (digits and + only).</summary>
    public string PhoneLink => new((Phone ?? "").Where(c => char.IsDigit(c) || c == '+').ToArray());

    public IReadOnlyList<string> AddressLines => Lines(Address);
    public string? AddressOneLine => AddressLines.Count == 0 ? null : string.Join(", ", AddressLines);
    public IReadOnlyList<string> HoursLines => Lines(OpeningHours);

    public string? DirectionsUrl =>
        !string.IsNullOrWhiteSpace(MapUrl) && Uri.TryCreate(MapUrl, UriKind.Absolute, out var u) && u.Scheme is "https" or "http"
            ? MapUrl
            : AddressOneLine is null ? null
            : "https://www.google.com/maps/search/?api=1&query=" + Uri.EscapeDataString(Name + ", " + AddressOneLine);

    /// <summary>wa.me link; UK numbers starting 07 become 447.</summary>
    public string? WhatsAppLink(string? message = null)
    {
        var digits = new string((WhatsApp ?? "").Where(char.IsDigit).ToArray());
        if (digits.Length < 10)
            return null;
        if (digits.StartsWith('0'))
            digits = "44" + digits[1..];
        return "https://wa.me/" + digits + (string.IsNullOrWhiteSpace(message) ? "" : "?text=" + Uri.EscapeDataString(message));
    }

    private static string? WithLineBreaks(string? value) =>
        value?.Replace("\\n", "\n").Replace("\r\n", "\n");

    private static IReadOnlyList<string> Lines(string? value) =>
        (value ?? "").Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}
