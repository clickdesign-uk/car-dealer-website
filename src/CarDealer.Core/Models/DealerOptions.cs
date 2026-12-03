namespace CarDealer.Core.Models;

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

    /// <summary>Short description for search results, e.g. "Quality used cars in your town".</summary>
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

    // ---- Website text (usually edited on the admin Settings page) ----

    /// <summary>Big heading on the home page.</summary>
    public string? BannerTitle { get; set; }
    public string? BannerSubtitle { get; set; }

    /// <summary>Home page title for Google. Empty = the dealer name and tagline.</summary>
    public string? MetaTitle { get; set; }
    public string? MetaDescription { get; set; }
    public string? MetaKeywords { get; set; }
    /// <summary>The code from Google Search Console's "HTML tag" check.</summary>
    public string? GoogleSiteVerification { get; set; }

    public string? FacebookUrl { get; set; }
    public string? InstagramUrl { get; set; }
    public string? TwitterUrl { get; set; }
    public string? YouTubeUrl { get; set; }
    public string? TikTokUrl { get; set; }
    public string? LinkedInUrl { get; set; }

    /// <summary>Short paragraph in the footer. Empty = the tagline.</summary>
    public string? FooterAbout { get; set; }
    /// <summary>Text after the © year in the footer. Empty = the dealer name.</summary>
    public string? FooterCopyright { get; set; }

    /// <summary>The About page. Empty text = the page isn't shown.</summary>
    public string? AboutTitle { get; set; }
    public string? AboutText { get; set; }
    public string? AboutHighlights { get; set; }

    // ---- Helpers for the pages ----

    public bool HasAboutPage => !string.IsNullOrWhiteSpace(AboutText);

    public IReadOnlyList<string> AboutParagraphs =>
        (AboutText ?? "").Replace("\r\n", "\n").Split("\n\n", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    /// <summary>Cards beside the About text.</summary>
    public IReadOnlyList<AboutHighlight> Highlights => AboutHighlight.Parse(AboutHighlights);

    /// <summary>Social links that are filled in, as (name, Bootstrap icon, address). Only http(s) addresses are used.</summary>
    public IReadOnlyList<(string Name, string Icon, string Url)> SocialLinks =>
        new (string Name, string Icon, string? Url)[]
        {
            ("Facebook", "bi-facebook", FacebookUrl),
            ("Instagram", "bi-instagram", InstagramUrl),
            ("X (Twitter)", "bi-twitter-x", TwitterUrl),
            ("YouTube", "bi-youtube", YouTubeUrl),
            ("TikTok", "bi-tiktok", TikTokUrl),
            ("LinkedIn", "bi-linkedin", LinkedInUrl),
        }
        .Where(s => IsWebAddress(s.Url))
        .Select(s => (s.Name, s.Icon, s.Url!))
        .ToList();

    public static bool IsWebAddress(string? url) =>
        !string.IsNullOrWhiteSpace(url) && Uri.TryCreate(url, UriKind.Absolute, out var u) && u.Scheme is "https" or "http";

    /// <summary>A copy with every filled-in value from the admin Settings page on top.</summary>
    public DealerOptions WithOverrides(SiteSettings? s)
    {
        var copy = (DealerOptions)MemberwiseClone();
        if (s is null)
            return copy;
        static string? Pick(string? saved, string? current) => string.IsNullOrWhiteSpace(saved) ? current : saved.Trim();
        copy.Name = Pick(s.Name, Name) ?? Name;
        copy.Tagline = Pick(s.Tagline, Tagline);
        copy.Phone = Pick(s.Phone, Phone);
        copy.Email = Pick(s.Email, Email);
        copy.WhatsApp = Pick(s.WhatsApp, WhatsApp);
        copy.Address = Pick(s.Address, Address);
        copy.OpeningHours = Pick(s.OpeningHours, OpeningHours);
        copy.MapUrl = Pick(s.MapUrl, MapUrl);
        copy.PrimaryColour = Pick(s.PrimaryColour, PrimaryColour);
        copy.FcaStatement = Pick(s.FcaStatement, FcaStatement);
        copy.BannerTitle = Pick(s.BannerTitle, BannerTitle);
        copy.BannerSubtitle = Pick(s.BannerSubtitle, BannerSubtitle);
        copy.MetaTitle = Pick(s.MetaTitle, MetaTitle);
        copy.MetaDescription = Pick(s.MetaDescription, MetaDescription);
        copy.MetaKeywords = Pick(s.MetaKeywords, MetaKeywords);
        copy.GoogleSiteVerification = Pick(s.GoogleSiteVerification, GoogleSiteVerification);
        copy.FacebookUrl = Pick(s.FacebookUrl, FacebookUrl);
        copy.InstagramUrl = Pick(s.InstagramUrl, InstagramUrl);
        copy.TwitterUrl = Pick(s.TwitterUrl, TwitterUrl);
        copy.YouTubeUrl = Pick(s.YouTubeUrl, YouTubeUrl);
        copy.TikTokUrl = Pick(s.TikTokUrl, TikTokUrl);
        copy.LinkedInUrl = Pick(s.LinkedInUrl, LinkedInUrl);
        copy.FooterAbout = Pick(s.FooterAbout, FooterAbout);
        copy.FooterCopyright = Pick(s.FooterCopyright, FooterCopyright);
        copy.AboutTitle = Pick(s.AboutTitle, AboutTitle);
        copy.AboutText = Pick(s.AboutText, AboutText);
        copy.AboutHighlights = Pick(s.AboutHighlights, AboutHighlights);
        return copy;
    }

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

/// <summary>A small card on the About page, e.g. "Fair prices".</summary>
public record AboutHighlight(string Icon, string Title, string Text)
{
    public static IReadOnlyList<AboutHighlight> Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return [];
        try { return System.Text.Json.JsonSerializer.Deserialize<List<AboutHighlight>>(json) ?? []; }
        catch (System.Text.Json.JsonException) { return []; }
    }

    public static string? ToJson(IReadOnlyCollection<AboutHighlight> items) =>
        items.Count == 0 ? null : System.Text.Json.JsonSerializer.Serialize(items);
}
