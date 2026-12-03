namespace CarDealer.Core.Models;

/// <summary>Search and filter values from the listings page query string.</summary>
public class CarSearch
{
    public string? Keyword { get; set; }
    public string? Make { get; set; }
    public string? Model { get; set; }
    public string? Variant { get; set; }
    public string? Colour { get; set; }
    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
    public int? MaxMileage { get; set; }
    public int? MinYear { get; set; }
    public int? MaxYear { get; set; }
    public BodyType? BodyType { get; set; }
    public int? MinEngine { get; set; }
    public int? MaxEngine { get; set; }
    public bool Ulez { get; set; }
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
