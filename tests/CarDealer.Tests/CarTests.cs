using CarDealer.Web.Data;
using CarDealer.Web.Models;
using Xunit;

namespace CarDealer.Tests;

public class CarTests
{
    [Theory]
    [InlineData("2019 Ford Fiesta 1.0 EcoBoost Titanium", "2019-ford-fiesta-1-0-ecoboost-titanium")]
    [InlineData("  BMW  3 Series -- 320d ", "bmw-3-series-320d")]
    [InlineData("Citroën C3", "citro-n-c3")]
    [InlineData("", "")]
    public void Slugify_makes_url_friendly_text(string input, string expected) =>
        Assert.Equal(expected, Car.Slugify(input));

    [Fact]
    public void Title_skips_empty_variant()
    {
        var car = new Car { Year = 2020, Make = "Nissan", Model = "Qashqai", Variant = null };
        Assert.Equal("2020 Nissan Qashqai", car.Title);
    }

    [Fact]
    public void Price_and_mileage_use_uk_format()
    {
        var car = new Car { Price = 9495, Mileage = 32150 };
        Assert.Equal("£9,495", car.PriceText);
        Assert.Equal("32,150 miles", car.MileageText);
    }

    [Theory]
    [InlineData(1498, "1.5L")]
    [InlineData(999, "1.0L")]
    [InlineData(null, null)]
    public void Engine_size_shown_in_litres(int? cc, string? expected) =>
        Assert.Equal(expected, new Car { EngineSizeCc = cc }.EngineText);

    [Theory]
    [InlineData("ab19 cde", "AB19CDE")]
    [InlineData(" AB-19-CDE ", "AB19CDE")]
    [InlineData(null, "")]
    public void Registration_is_normalised(string? input, string expected) =>
        Assert.Equal(expected, Car.NormaliseRegistration(input));

    [Fact]
    public void Display_name_uses_attribute()
    {
        Assert.Equal("Plug-in hybrid", FuelType.PluginHybrid.DisplayName());
        Assert.Equal("Petrol", FuelType.Petrol.DisplayName());
    }
}

public class CarQueryTests
{
    private static IQueryable<Car> Stock() => new List<Car>
    {
        new() { Id = 1, Make = "Ford", Model = "Fiesta", Price = 9495, Mileage = 32000, Year = 2019, FuelType = FuelType.Petrol, Status = CarStatus.Available },
        new() { Id = 2, Make = "BMW", Model = "3 Series", Price = 16495, Mileage = 54000, Year = 2018, FuelType = FuelType.Diesel, Status = CarStatus.Available },
        new() { Id = 3, Make = "Toyota", Model = "Yaris", Price = 13750, Mileage = 18000, Year = 2021, FuelType = FuelType.Hybrid, Status = CarStatus.Reserved },
        new() { Id = 4, Make = "Ford", Model = "Focus", Price = 7995, Mileage = 70000, Year = 2016, FuelType = FuelType.Petrol, Status = CarStatus.Sold },
        new() { Id = 5, Make = "Kia", Model = "Ceed", Price = 11000, Mileage = 40000, Year = 2019, FuelType = FuelType.Petrol, Status = CarStatus.Draft },
    }.AsQueryable();

    [Fact]
    public void Hides_sold_and_draft_cars()
    {
        var ids = CarQuery.Apply(Stock(), new CarSearch()).Select(c => c.Id).ToList();
        Assert.Equal(new[] { 1, 2, 3 }, ids.OrderBy(i => i).ToArray());
    }

    [Fact]
    public void Filters_by_make_and_max_price()
    {
        var result = CarQuery.Apply(Stock(), new CarSearch { Make = "Ford", MaxPrice = 10000 }).ToList();
        Assert.Single(result);
        Assert.Equal(1, result[0].Id);
    }

    [Fact]
    public void Filters_by_fuel_mileage_and_year()
    {
        Assert.Equal(new[] { 3 }, CarQuery.Apply(Stock(), new CarSearch { FuelType = FuelType.Hybrid }).Select(c => c.Id).ToArray());
        Assert.Equal(new[] { 3 }, CarQuery.Apply(Stock(), new CarSearch { MaxMileage = 20000 }).Select(c => c.Id).ToArray());
        Assert.Equal(new[] { 3 }, CarQuery.Apply(Stock(), new CarSearch { MinYear = 2020 }).Select(c => c.Id).ToArray());
    }

    [Fact]
    public void Keyword_matches_model()
    {
        Assert.Equal(new[] { 3 }, CarQuery.Apply(Stock(), new CarSearch { Keyword = "Yaris" }).Select(c => c.Id).ToArray());
    }

    [Fact]
    public void Sorts_by_price()
    {
        var asc = CarQuery.Apply(Stock(), new CarSearch { Sort = "price-asc" }).Select(c => c.Id).ToList();
        var desc = CarQuery.Apply(Stock(), new CarSearch { Sort = "price-desc" }).Select(c => c.Id).ToList();
        Assert.Equal(new[] { 1, 3, 2 }, asc.ToArray());
        Assert.Equal(new[] { 2, 3, 1 }, desc.ToArray());
    }
}
