using CarDealer.Web.Data;
using CarDealer.Web.Models;
using CarDealer.Web.Services;
using Xunit;

namespace CarDealer.Tests;

public class MarketplaceListingTests
{
    private static readonly Seller Approved = new() { Id = 1, Name = "Northside Motors", Slug = "northside-motors", Type = SellerType.Dealer, Status = SellerStatus.Approved };
    private static readonly Seller Waiting = new() { Id = 2, Name = "New Dealer", Slug = "new-dealer", Type = SellerType.Dealer, Status = SellerStatus.Pending };
    private static readonly Seller Suspended = new() { Id = 3, Name = "Gone", Slug = "gone", Type = SellerType.Dealer, Status = SellerStatus.Suspended };
    private static readonly Seller Private = new() { Id = 4, Name = "Sam", Slug = "sam", Type = SellerType.Private, Status = SellerStatus.Approved };

    private static Car CarFor(int id, Seller? seller, CarStatus status = CarStatus.Available) => new()
    {
        Id = id, Make = "Ford", Model = "Fiesta", Year = 2020, Price = 9000 + id, Mileage = 30000,
        Status = status, Seller = seller, SellerId = seller?.Id, CreatedAt = DateTime.UtcNow.AddDays(-id),
    };

    private static IQueryable<Car> Stock() => new List<Car>
    {
        CarFor(1, null),                          // owner's own car
        CarFor(2, Approved),                      // approved dealer
        CarFor(3, Waiting),                       // dealer not approved yet
        CarFor(4, Suspended),                     // suspended dealer
        CarFor(5, Private),                       // approved private advert
        CarFor(6, Private, CarStatus.Pending),    // private advert waiting for checking
        CarFor(7, Private, CarStatus.Rejected),   // sent back for changes
    }.AsQueryable();

    private static int[] Ids(CarSearch s) => CarQuery.Apply(Stock(), s).Select(c => c.Id).OrderBy(i => i).ToArray();

    [Fact]
    public void Only_approved_sellers_and_checked_adverts_are_listed() =>
        Assert.Equal(new[] { 1, 2, 5 }, Ids(new CarSearch()));

    [Fact]
    public void Filters_by_dealer() =>
        Assert.Equal(new[] { 2 }, Ids(new CarSearch { Dealer = "northside-motors" }));

    [Fact]
    public void Filters_private_sellers_only() =>
        Assert.Equal(new[] { 5 }, Ids(new CarSearch { SellerType = SellerType.Private }));

    [Fact]
    public void Dealers_only_includes_the_owners_stock() =>
        Assert.Equal(new[] { 1, 2 }, Ids(new CarSearch { SellerType = SellerType.Dealer }));

    [Fact]
    public void Pending_and_rejected_have_friendly_names()
    {
        Assert.Equal("Waiting for approval", CarStatus.Pending.DisplayName());
        Assert.Equal("Needs changes", CarStatus.Rejected.DisplayName());
    }
}

public class CommissionTests
{
    [Fact]
    public void No_commission_on_the_owners_own_cars() =>
        Assert.Null(Commission.For(10000, null));

    [Fact]
    public void No_commission_when_rate_is_zero() =>
        Assert.Null(Commission.For(10000, new Seller { CommissionPercent = 0 }));

    [Theory]
    [InlineData("10000", "2", "200")]
    [InlineData("8995", "1.5", "134.93")]
    [InlineData("4999", "3", "149.97")]
    public void Percent_of_the_sale_price_rounded_to_pence(string price, string percent, string expected) =>
        Assert.Equal(decimal.Parse(expected, System.Globalization.CultureInfo.InvariantCulture),
            Commission.For(decimal.Parse(price, System.Globalization.CultureInfo.InvariantCulture),
                new Seller { CommissionPercent = decimal.Parse(percent, System.Globalization.CultureInfo.InvariantCulture) }));
}

public class SellerTests
{
    [Theory]
    [InlineData("BL3 2BB", "BL3")]
    [InlineData("bl1 1aa", "BL1")]
    [InlineData("M11AE", "M1")]
    [InlineData("BL33AB", "BL3")]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void Postcode_area_hides_the_full_postcode(string? postcode, string? expected) =>
        Assert.Equal(expected, new Seller { Postcode = postcode }.PostcodeArea);

    [Fact]
    public void Private_sellers_get_no_directions_link()
    {
        var s = new Seller { Name = "Sam", Type = SellerType.Private, Address = "1 Home Road", Postcode = "BL3 2BB" };
        Assert.Null(s.DirectionsUrl);
    }

    [Fact]
    public void Dealers_get_a_directions_link()
    {
        var s = new Seller { Name = "Valley Car Sales", Type = SellerType.Dealer, Address = @"2 Sample Street\nBolton", Postcode = "BL3 2BB" };
        Assert.StartsWith("https://www.google.com/maps/search/?api=1&query=Valley%20Car%20Sales", s.DirectionsUrl);
        Assert.Equal(new[] { "2 Sample Street", "Bolton" }, s.AddressLines.ToArray());
    }

    [Fact]
    public void Slugs_are_url_friendly() =>
        Assert.Equal("bob-s-cars-bolton", Seller.MakeSlug("Bob's Cars (Bolton)"));
}
