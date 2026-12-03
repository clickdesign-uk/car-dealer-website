using System.Net;
using System.Text.RegularExpressions;
using CarDealer.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace CarDealer.Tests;

/// <summary>Brands / models / variants, deactivating listings, the car form, filters and the About page editor.</summary>
public class CatalogueAndListingTests(TestWebsite site) : IClassFixture<TestWebsite>
{
    private static Dictionary<string, string> Form(Car c) => new()
    {
        ["Make"] = c.Make, ["Model"] = c.Model, ["Variant"] = c.Variant ?? "", ["Year"] = c.Year.ToString(), ["Price"] = "8995.50",
        ["Mileage"] = c.Mileage.ToString(), ["FuelType"] = c.FuelType.ToString(), ["Transmission"] = c.Transmission.ToString(),
        ["BodyType"] = c.BodyType.ToString(), ["Colour"] = c.Colour ?? "", ["Status"] = c.Status.ToString(), ["UlezCompliant"] = "true",
    };

    private Task<Car> AddCarAsync(string make, string model, string variant, Action<Car>? change = null) => site.WithDbAsync(async db =>
    {
        var car = new Car { Make = make, Model = model, Variant = variant, Year = 2020, Price = 9000, Mileage = 100, Colour = "Teal" };
        change?.Invoke(car);
        db.Cars.Add(car);
        await db.SaveChangesAsync();
        return car;
    });

    [Fact]
    public async Task Saving_a_car_accepts_pence_keeps_it_active_and_adds_new_names_to_the_lists()
    {
        var car = await AddCarAsync("Nova", "One", "Base");
        var admin = await site.SignedInAdminAsync();

        // The browser's own check: the price box must allow the value it's given.
        var page = await TestWebsite.PageAsync(admin, $"/admin/cars/{car.Id}");
        var price = Regex.Match(page, "<input[^>]*name=\"Price\"[^>]*>").Value;
        Assert.Contains("step=\"0.01\"", price);
        Assert.Contains("value=\"9000\"", price);

        var form = Form(car);
        form["Variant"] = "Brand new trim";
        var response = await TestWebsite.PostFormAsync(admin, $"/admin/cars/{car.Id}", $"/admin/cars/{car.Id}", form);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        var saved = await site.WithDbAsync(db => db.Cars.SingleAsync(c => c.Id == car.Id));
        Assert.Equal(8995.50m, saved.Price);
        Assert.True(saved.IsActive);
        Assert.True(await site.WithDbAsync(db => db.CarVariants.AnyAsync(v => v.Name == "Brand new trim" && v.Model!.Name == "One" && v.Model.Brand!.Name == "Nova")));
        Assert.Contains("Brand new trim", await TestWebsite.PageAsync(admin, "/admin/cars/catalogue"));
    }

    [Fact]
    public async Task Deactivated_cars_disappear_from_the_website_until_activated()
    {
        var car = await AddCarAsync("Hidden", "Gem", "Test");
        var admin = await site.SignedInAdminAsync();
        var visitor = site.NewVisitor();
        var url = $"/cars/{car.Id}/{car.Slug}";
        Assert.Equal(HttpStatusCode.OK, (await visitor.GetAsync(url)).StatusCode);

        await TestWebsite.PostFormAsync(admin, "/admin/cars", $"/admin/cars/{car.Id}/active", new() { ["active"] = "false" });
        Assert.Equal(HttpStatusCode.NotFound, (await visitor.GetAsync(url)).StatusCode);
        Assert.DoesNotContain(url, await TestWebsite.PageAsync(visitor, "/cars?Make=Hidden"));
        Assert.DoesNotContain(url, await TestWebsite.PageAsync(visitor, "/sitemap.xml"));
        Assert.Contains("Hidden Gem", await TestWebsite.PageAsync(admin, "/admin/cars?active=false"));

        await TestWebsite.PostFormAsync(admin, "/admin/cars", $"/admin/cars/{car.Id}/active", new() { ["active"] = "true" });
        Assert.Equal(HttpStatusCode.OK, (await visitor.GetAsync(url)).StatusCode);
    }

    [Fact]
    public async Task Renaming_a_brand_renames_it_on_cars_and_used_brands_cannot_be_deleted()
    {
        var car = await AddCarAsync("Oldname", "X1", "S");
        await site.WithDbAsync(async db => { await CarCatalogue.AddMissingAsync(db, [car]); return 0; });
        var id = await site.WithDbAsync(db => db.CarBrands.Where(b => b.Name == "Oldname").Select(b => b.Id).SingleAsync());
        var admin = await site.SignedInAdminAsync();

        await TestWebsite.PostFormAsync(admin, "/admin/brands", "/admin/catalogue/Brand/save",
            new() { ["id"] = id.ToString(), ["name"] = "Newname", ["isActive"] = "true" });
        Assert.Equal("Newname", await site.WithDbAsync(db => db.Cars.Where(c => c.Id == car.Id).Select(c => c.Make).SingleAsync()));

        await TestWebsite.PostFormAsync(admin, "/admin/brands", $"/admin/catalogue/Brand/{id}/delete", new());
        Assert.True(await site.WithDbAsync(db => db.CarBrands.AnyAsync(b => b.Id == id)));
        foreach (var url in new[] { "/admin/brands", $"/admin/models?parent={id}", "/admin/variants?sort=name_desc" })
            await TestWebsite.PageAsync(admin, url);
    }

    [Fact]
    public async Task Every_filter_narrows_the_list()
    {
        await AddCarAsync("Filterco", "Match", "GT", c => { c.Year = 2018; c.EngineSizeCc = 1600; c.BodyType = BodyType.Estate; c.UlezCompliant = true; });
        await AddCarAsync("Filterco", "Other", "SE", c => { c.Year = 2008; c.EngineSizeCc = 3000; c.BodyType = BodyType.Van; c.Colour = "Pink"; c.Price = 50000; });
        var visitor = site.NewVisitor();

        foreach (var filter in new[] { "Model=Match", "Model=Match&Variant=GT", "MinYear=2015", "MaxPrice=20000", "MaxEngine=2000", "BodyType=Estate", "Colour=Teal", "Ulez=true" })
        {
            var html = await TestWebsite.PageAsync(visitor, "/cars?Make=Filterco&" + filter);
            Assert.True(html.Contains("2018 Filterco Match") && !html.Contains("2008 Filterco Other"), filter);
        }
        var older = await TestWebsite.PageAsync(visitor, "/cars?Make=Filterco&MaxYear=2010&MinEngine=2500&MinPrice=40000");
        Assert.True(older.Contains("2008 Filterco Other") && !older.Contains("2018 Filterco Match"));
        Assert.Equal("[\"Match\",\"Other\"]", await TestWebsite.PageAsync(visitor, "/cars/models?make=Filterco"));
    }

    [Fact]
    public async Task About_page_is_saved_in_the_database_and_survives_saving_the_settings()
    {
        var admin = await site.SignedInAdminAsync();
        var token = await TestWebsite.TokenAsync(admin, "/admin/about");
        var response = await admin.PostAsync("/admin/about", new FormUrlEncodedContent(
        [
            new("__RequestVerificationToken", token), new("title", "Who we are"), new("text", "Family run since 1990."),
            new("icons", "bi-star"), new("titles", "Trusted"), new("texts", "By locals"), new("icons", ""), new("titles", ""), new("texts", ""),
        ]));
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        await TestWebsite.PostFormAsync(admin, "/admin/settings", "/admin/settings", new()
        {
            ["hours.Show"] = "true",
            ["hours.Days[0].Open"] = "true", ["hours.Days[0].From"] = "08:00", ["hours.Days[0].To"] = "20:00",
            ["hours.Days[1].Open"] = "true", ["hours.Days[1].From"] = "08:00", ["hours.Days[1].To"] = "20:00",
            ["hours.Days[2].Open"] = "true", ["hours.Days[2].From"] = "08:00", ["hours.Days[2].To"] = "20:00",
            ["hours.Days[3].Open"] = "true", ["hours.Days[3].From"] = "08:00", ["hours.Days[3].To"] = "20:00",
            ["hours.Days[4].Open"] = "true", ["hours.Days[4].From"] = "08:00", ["hours.Days[4].To"] = "20:00",
            ["hours.Days[5].From"] = "09:00", ["hours.Days[6].From"] = "09:00",
            ["FacebookUrl"] = "https://facebook.com/testdealer",
        });

        Assert.Equal("Family run since 1990.", await site.WithDbAsync(db => db.SiteSettings.Select(s => s.AboutText).SingleAsync()));
        var about = await TestWebsite.PageAsync(site.NewVisitor(), "/about");
        Assert.Contains("Who we are", about);
        Assert.Contains("Trusted", about);
        // Opening times and social links in the top bar.
        var topBar = Regex.Match(about, "class=\"site-topbar\">.*?<nav", RegexOptions.Singleline).Value;
        Assert.Contains("Mon-Fri: 8am-8pm", topBar);
        Assert.Contains("https://facebook.com/testdealer", topBar);
    }
}
