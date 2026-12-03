using CarDealer.Core.Models;

namespace CarDealer.Core.Models;

/// <summary>Marketplace commission on a sale.</summary>
public static class Commission
{
    /// <summary>Commission for a sale at <paramref name="salePrice"/>; null for the site owner's own cars.</summary>
    public static decimal? For(decimal salePrice, Seller? seller) =>
        seller is null || seller.CommissionPercent <= 0
            ? null
            : Math.Round(salePrice * seller.CommissionPercent / 100m, 2, MidpointRounding.AwayFromZero);
}
