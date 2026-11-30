using CarDealer.Web.Models;

namespace CarDealer.Web.Data;

/// <summary>Search, filter and sort rules for the public listings. Kept separate so it can be unit tested.</summary>
public static class CarQuery
{
    /// <summary>
    /// Cars that appear in public listings: available or reserved, and (on a marketplace) only from
    /// approved sellers. Drafts, sold cars, adverts waiting for approval and suspended sellers are hidden.
    /// </summary>
    public static IQueryable<Car> Listed(IQueryable<Car> cars) =>
        cars.Where(c => (c.Status == CarStatus.Available || c.Status == CarStatus.Reserved) &&
                        (c.SellerId == null || c.Seller!.Status == SellerStatus.Approved));

    public static IQueryable<Car> Apply(IQueryable<Car> cars, CarSearch s)
    {
        var q = Listed(cars);

        if (!string.IsNullOrWhiteSpace(s.Keyword))
        {
            var k = s.Keyword.Trim();
            q = q.Where(c => c.Make.Contains(k) || c.Model.Contains(k) || (c.Variant != null && c.Variant.Contains(k)));
        }
        if (!string.IsNullOrWhiteSpace(s.Make))
            q = q.Where(c => c.Make == s.Make);
        if (s.MinPrice is decimal minPrice)
            q = q.Where(c => c.Price >= minPrice);
        if (s.MaxPrice is decimal maxPrice)
            q = q.Where(c => c.Price <= maxPrice);
        if (s.MaxMileage is int maxMileage)
            q = q.Where(c => c.Mileage <= maxMileage);
        if (s.MinYear is int minYear)
            q = q.Where(c => c.Year >= minYear);
        if (s.FuelType is FuelType fuel)
            q = q.Where(c => c.FuelType == fuel);
        if (s.Transmission is Transmission gearbox)
            q = q.Where(c => c.Transmission == gearbox);
        if (!string.IsNullOrWhiteSpace(s.Dealer))
            q = q.Where(c => c.Seller != null && c.Seller.Slug == s.Dealer);
        if (s.SellerType is SellerType.Private)
            q = q.Where(c => c.Seller != null && c.Seller.Type == SellerType.Private);
        else if (s.SellerType is SellerType.Dealer)
            q = q.Where(c => c.Seller == null || c.Seller.Type == SellerType.Dealer);

        return s.Sort switch
        {
            "price-asc" => q.OrderBy(c => c.Price).ThenBy(c => c.Id),
            "price-desc" => q.OrderByDescending(c => c.Price).ThenBy(c => c.Id),
            "mileage" => q.OrderBy(c => c.Mileage).ThenBy(c => c.Id),
            "year" => q.OrderByDescending(c => c.Year).ThenBy(c => c.Id),
            _ => q.OrderByDescending(c => c.Featured).ThenByDescending(c => c.CreatedAt).ThenByDescending(c => c.Id),
        };
    }
}
