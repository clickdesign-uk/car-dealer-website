namespace CarDealer.Web.Models;

public record MakeCount(string Make, int Count);

public class HomeViewModel
{
    public required IReadOnlyList<Car> Featured { get; init; }
    public required IReadOnlyList<Car> Latest { get; init; }
    public required IReadOnlyList<MakeCount> Makes { get; init; }
    public int StockCount { get; init; }
    /// <summary>Brands in stock, in the order set in the admin.</summary>
    public IReadOnlyList<MakeCount> TopBrands { get; init; } = [];
    /// <summary>Average of the reviews shown on the website, or null when there are none.</summary>
    public double? Rating { get; init; }
    public required EnquiryForm Enquiry { get; init; }

    /// <summary>Marketplace: dealers to show on the home page.</summary>
    public IReadOnlyList<Seller> Dealers { get; init; } = [];

    /// <summary>Customer reviews ticked "show on the website", in display order.</summary>
    public IReadOnlyList<Testimonial> Testimonials { get; init; } = [];
}
