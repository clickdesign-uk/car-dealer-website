namespace CarDealer.Web.Models;

public record MakeCount(string Make, int Count);

public class HomeViewModel
{
    public required IReadOnlyList<Car> Featured { get; init; }
    public required IReadOnlyList<Car> Latest { get; init; }
    public required IReadOnlyList<MakeCount> Makes { get; init; }
    public int StockCount { get; init; }
    public decimal? LowestPrice { get; init; }
    public required EnquiryForm Enquiry { get; init; }

    /// <summary>Marketplace: dealers to show on the home page.</summary>
    public IReadOnlyList<Seller> Dealers { get; init; } = [];
}
