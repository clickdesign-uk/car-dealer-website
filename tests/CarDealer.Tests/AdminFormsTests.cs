using System.Net;
using CarDealer.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace CarDealer.Tests;

/// <summary>Opening hours editor, WhatsApp numbers, and what happens after saving in the admin.</summary>
public class AdminFormsTests(TestWebsite site) : IClassFixture<TestWebsite>
{
    [Theory]
    [InlineData("Mon-Fri: 9am-6pm\nSat: 9am-5pm\nSun: Closed", "Mon-Fri: 9am-6pm\nSat: 9am-5pm\nSun: Closed")]
    [InlineData("Mon-Fri 9am-6pm | Sat 9am-5pm | Sun closed", "Mon-Fri: 9am-6pm\nSat: 9am-5pm\nSun: Closed")]
    [InlineData("Monday to Saturday: 09:30 - 17:00", "Mon-Sat: 9:30am-5pm\nSun: Closed")]
    [InlineData("Mon-Fri: 9-6\nSat: 9-5", "Mon-Fri: 9am-6pm\nSat: 9am-5pm\nSun: Closed")]
    [InlineData("Sat-Mon: 12pm-4pm", "Mon: 12pm-4pm\nTue-Fri: Closed\nSat-Sun: 12pm-4pm")]
    [InlineData("Mon-Sun: 9am-5pm\nBank holidays: closed", "Mon-Sun: 9am-5pm\nBank holidays: closed")]
    [InlineData("By appointment only", "By appointment only")]
    [InlineData("Mon: 13pm-99pm", "Mon: 13pm-99pm")]
    [InlineData(null, null)]
    public void Opening_hours_text_is_read_and_written_back(string? text, string? expected) =>
        Assert.Equal(expected, OpeningHoursForm.Parse(text).ToText());

    [Theory]
    [InlineData("44", "07700 900123", "+44 7700900123")]
    [InlineData("44", "7700 900123", "+44 7700900123")]
    [InlineData("353", "085 123 4567", "+353 851234567")]
    [InlineData("44", "+92 300 1234567", "+92 3001234567")]
    [InlineData("", "+998 90 123 4567", "+998901234567")]
    [InlineData("44", " ", null)]
    public void WhatsApp_numbers_are_saved_with_the_country_code(string code, string number, string? expected)
    {
        Assert.Equal((expected, null), WhatsAppNumber.Read(code, number));
        if (expected is null) return;
        // Opening the form again and saving it changes nothing.
        var (c, n) = WhatsAppNumber.Split(expected);
        Assert.Equal(expected, WhatsAppNumber.Read(c, n).Value);
    }

    [Theory]
    [InlineData("", "7700 900123")]
    [InlineData("44", "7700")]
    [InlineData("44", "call me")]
    public void Bad_WhatsApp_numbers_are_refused(string code, string number) =>
        Assert.NotNull(WhatsAppNumber.Read(code, number).Error);

    [Fact]
    public async Task Settings_problems_are_listed_at_the_top_and_nothing_is_saved()
    {
        var admin = await site.SignedInAdminAsync();
        var response = await TestWebsite.PostFormAsync(admin, "/admin/settings", "/admin/settings", new()
        {
            ["Name"] = "Not saved", ["whatsAppCode"] = "", ["WhatsApp"] = "7700 900123",
            ["hours.Show"] = "true", ["hours.Days[0].Open"] = "true", ["hours.Days[0].From"] = "18:00", ["hours.Days[0].To"] = "09:00",
        });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
        Assert.DoesNotContain("value=\"yourname\"", html); // the TikTok placeholder must not become a value
        var top = html[html.IndexOf("id=\"formErrors\"", StringComparison.Ordinal)..html.IndexOf("<form method=\"post\" novalidate", StringComparison.Ordinal)];
        Assert.Contains("Choose the country code", top);
        Assert.Contains("Monday's closing time must be after", top);
        Assert.Contains("value=\"7700 900123\"", html); // what was typed is kept
        Assert.False(await site.WithDbAsync(db => db.SiteSettings.AnyAsync(s => s.Name == "Not saved")));
    }

    [Fact]
    public async Task Saving_a_car_goes_to_the_list_with_a_message()
    {
        var car = await site.WithDbAsync(db => db.Cars.AsNoTracking().FirstAsync());
        var admin = await site.SignedInAdminAsync();
        var fields = new Dictionary<string, string>
        {
            ["Make"] = car.Make, ["Model"] = car.Model, ["Year"] = car.Year.ToString(), ["Price"] = "5000", ["Mileage"] = "10", ["Colour"] = "Blue",
            ["FuelType"] = car.FuelType.ToString(), ["Transmission"] = car.Transmission.ToString(), ["BodyType"] = car.BodyType.ToString(), ["Status"] = "Available",
        };
        var edited = await TestWebsite.PostFormAsync(admin, $"/admin/cars/{car.Id}", $"/admin/cars/{car.Id}", fields);
        Assert.Equal("/admin/cars", TestWebsite.Where(edited));
        var list = await TestWebsite.PageAsync(admin, "/admin/cars");
        Assert.Contains(" saved.", list);
        Assert.Contains("data-label=\"Created\"", list);

        Assert.Equal("/admin/cars", TestWebsite.Where(await TestWebsite.PostFormAsync(admin, "/admin/cars/new", "/admin/cars/new", fields)));
        var withPhotos = await TestWebsite.PostFormAsync(admin, "/admin/cars/new", "/admin/cars/new", new(fields) { ["addPhotos"] = "true" });
        Assert.Matches(@"^/admin/cars/\d+$", TestWebsite.Where(withPhotos));
    }

    [Fact]
    public async Task Staff_passwords_need_eight_characters()
    {
        var admin = await site.SignedInAdminAsync();
        async Task<HttpStatusCode> Add(string password) => (await TestWebsite.PostFormAsync(admin, "/admin/users", "/admin/users",
            new() { ["Email"] = TestWebsite.Unique("eight"), ["Password"] = password })).StatusCode;
        Assert.Equal(HttpStatusCode.OK, await Add("seven77"));
        Assert.Equal(HttpStatusCode.Redirect, await Add("eight888"));
    }
}
