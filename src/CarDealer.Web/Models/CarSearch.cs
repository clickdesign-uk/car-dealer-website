namespace CarDealer.Web.Models;

/// <summary>Search and filter values from the listings page query string.</summary>
public class CarSearch
{
    public string? Keyword { get; set; }
    public string? Make { get; set; }
    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
    public int? MaxMileage { get; set; }
    public int? MinYear { get; set; }
    public FuelType? FuelType { get; set; }
    public Transmission? Transmission { get; set; }

    /// <summary>Marketplace: a dealer's page address (slug), e.g. "smith-motors".</summary>
    public string? Dealer { get; set; }

    /// <summary>Marketplace: only cars from dealers ("trade") or private sellers.</summary>
    public SellerType? SellerType { get; set; }

    /// <summary>newest (default), price-asc, price-desc, mileage, year</summary>
    public string? Sort { get; set; }

    public int Page { get; set; } = 1;
}

public class CarListViewModel
{
    public required CarSearch Search { get; init; }
    public required IReadOnlyList<Car> Cars { get; init; }
    public required IReadOnlyList<string> Makes { get; init; }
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
