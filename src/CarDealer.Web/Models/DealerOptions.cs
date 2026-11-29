namespace CarDealer.Web.Models;

/// <summary>Dealer details from the "Dealer" section of configuration.</summary>
public class DealerOptions
{
    public string Name { get; set; } = "Car Dealer";
    public string? Phone { get; set; }
    public string? Email { get; set; }

    /// <summary>Phone number for tel: links (digits and + only).</summary>
    public string PhoneLink => new((Phone ?? "").Where(c => char.IsDigit(c) || c == '+').ToArray());
}
