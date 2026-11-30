using System.Xml.Linq;
using CarDealer.Web.Data;
using CarDealer.Web.Models;
using Xunit;

namespace CarDealer.Tests;

public class DemoTests
{
    [Fact]
    public void Next_reset_is_later_today_before_the_hour()
    {
        var next = DemoOptions.NextReset(new DateTime(2026, 11, 30, 1, 15, 0), 3);
        Assert.Equal(new DateTime(2026, 11, 30, 3, 0, 0), next);
    }

    [Fact]
    public void Next_reset_is_tomorrow_after_the_hour()
    {
        var next = DemoOptions.NextReset(new DateTime(2026, 11, 30, 3, 0, 0), 3);
        Assert.Equal(new DateTime(2026, 12, 1, 3, 0, 0), next);
    }

    [Theory]
    [InlineData("Blue", 0)]
    [InlineData("Unknown colour", 1)]
    [InlineData(null, 5)]
    public void Sample_pictures_are_valid_svg(string? colour, int variant)
    {
        var svg = SampleCarPictures.Svg(colour, variant);
        var doc = XDocument.Parse(svg);
        Assert.Equal("svg", doc.Root!.Name.LocalName);
    }
}
