namespace CarDealer.Web.Models;

/// <summary>Dealer details from the "Dealer" section of configuration.</summary>
public class DealerOptions
{
    public string Name { get; set; } = "Car Dealer";
    public string? Phone { get; set; }
    public string? Email { get; set; }

    /// <summary>Shown on the contact page. Use \n for new lines.</summary>
    public string? Address { get; set; }

    /// <summary>Short description for search results, e.g. "Quality used cars in Bolton".</summary>
    public string? Tagline { get; set; }

    /// <summary>
    /// Finance wording shown in the footer if you offer finance, e.g.
    /// "ABC Motors Ltd is authorised and regulated by the Financial Conduct Authority (FRN 123456)..."
    /// </summary>
    public string? FcaStatement { get; set; }

    /// <summary>Phone number for tel: links (digits and + only).</summary>
    public string PhoneLink => new((Phone ?? "").Where(c => char.IsDigit(c) || c == '+').ToArray());
}
