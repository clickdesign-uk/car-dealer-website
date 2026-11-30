using CarDealer.Web.Models;
using CarDealer.Web.Services;
using Xunit;

namespace CarDealer.Tests;

public class BrandingTests
{
    [Theory]
    [InlineData("#0b6efd")]
    [InlineData("0B6EFD")]
    [InlineData("#06f")]
    public void Accepts_hex_colours(string hex)
    {
        var css = Branding.ThemeCssFor(hex);
        Assert.NotNull(css);
        Assert.Contains("--sm-primary:#", css);
    }

    [Fact]
    public void Expands_short_hex_and_works_out_rgb()
    {
        var css = Branding.ThemeCssFor("#06f")!;
        Assert.Contains("--sm-primary:#0066ff", css);
        Assert.Contains("--bs-primary-rgb:0,102,255", css);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("red")]
    [InlineData("#12345")]
    [InlineData("#000000;}body{display:none")]
    [InlineData("</style><script>alert(1)</script>")]
    public void Rejects_anything_else(string? value) =>
        Assert.Null(Branding.ThemeCssFor(value));
}

public class DealerOptionsTests
{
    [Fact]
    public void Address_and_hours_accept_backslash_n_from_settings()
    {
        var d = new DealerOptions { Name = "Bolton Cars", Address = @"1 High St\nBolton\nBL1 1AA", OpeningHours = "Mon-Fri: 9-6\\nSat: 9-5" };
        Assert.Equal(new[] { "1 High St", "Bolton", "BL1 1AA" }, d.AddressLines.ToArray());
        Assert.Equal("1 High St, Bolton, BL1 1AA", d.AddressOneLine);
        Assert.Equal(2, d.HoursLines.Count);
    }

    [Fact]
    public void Directions_link_is_built_from_the_address()
    {
        var d = new DealerOptions { Name = "Bolton Cars", Address = "1 High St, Bolton" };
        Assert.StartsWith("https://www.google.com/maps/search/?api=1&query=Bolton%20Cars", d.DirectionsUrl);
    }

    [Fact]
    public void Map_url_must_be_a_web_address()
    {
        var d = new DealerOptions { Address = "1 High St", MapUrl = "javascript:alert(1)" };
        Assert.StartsWith("https://www.google.com/maps/", d.DirectionsUrl);
    }

    [Theory]
    [InlineData("07700 900123", "https://wa.me/447700900123")]
    [InlineData("+44 7700 900123", "https://wa.me/447700900123")]
    [InlineData("123", null)]
    [InlineData(null, null)]
    public void WhatsApp_links_use_international_format(string? number, string? expected) =>
        Assert.Equal(expected, new DealerOptions { WhatsApp = number }.WhatsAppLink());

    [Fact]
    public void WhatsApp_message_is_encoded()
    {
        var link = new DealerOptions { WhatsApp = "07700900123" }.WhatsAppLink("Hi & hello");
        Assert.EndsWith("?text=Hi%20%26%20hello", link);
    }
}
