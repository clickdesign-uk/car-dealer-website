namespace CarDealer.Web.Models;

public class CarListViewModel
{
    public required CarSearch Search { get; init; }
    public required IReadOnlyList<Car> Cars { get; init; }
    public required IReadOnlyList<string> Makes { get; init; }
    /// <summary>Models of the chosen brand, variants of the chosen model, and colours in stock: for the filter dropdowns.</summary>
    public IReadOnlyList<string> Models { get; init; } = [];
    public IReadOnlyList<string> Variants { get; init; } = [];
    public IReadOnlyList<string> Colours { get; init; } = [];
    public int Total { get; init; }
    public int PageSize { get; init; }

    public int TotalPages => PageSize > 0 ? (int)Math.Ceiling(Total / (double)PageSize) : 1;

    /// <summary>Query string values for a paging link that keeps the current filters.</summary>
    public Dictionary<string, string> RouteFor(int page)
    {
        var s = Search;
        var values = new Dictionary<string, string?>
        {
            [nameof(s.Keyword)] = s.Keyword,
            [nameof(s.Make)] = s.Make,
            [nameof(s.Model)] = s.Model,
            [nameof(s.Variant)] = s.Variant,
            [nameof(s.Colour)] = s.Colour,
            [nameof(s.BodyType)] = s.BodyType?.ToString(),
            [nameof(s.MaxYear)] = s.MaxYear?.ToString(),
            [nameof(s.MinEngine)] = s.MinEngine?.ToString(),
            [nameof(s.MaxEngine)] = s.MaxEngine?.ToString(),
            [nameof(s.Ulez)] = s.Ulez ? "true" : null,
            [nameof(s.MinPrice)] = s.MinPrice?.ToString(),
            [nameof(s.MaxPrice)] = s.MaxPrice?.ToString(),
            [nameof(s.MaxMileage)] = s.MaxMileage?.ToString(),
            [nameof(s.MinYear)] = s.MinYear?.ToString(),
            [nameof(s.FuelType)] = s.FuelType?.ToString(),
            [nameof(s.Transmission)] = s.Transmission?.ToString(),
            [nameof(s.Dealer)] = s.Dealer,
            [nameof(s.SellerType)] = s.SellerType?.ToString(),
            [nameof(s.Sort)] = s.Sort,
            [nameof(s.Page)] = page.ToString(),
        };
        return values.Where(kv => !string.IsNullOrWhiteSpace(kv.Value))
                     .ToDictionary(kv => kv.Key, kv => kv.Value!);
    }
}
