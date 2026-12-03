using CarDealer.Web.Services;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace CarDealer.Tests;

/// <summary>Website settings saved in the admin sit on top of the "Dealer" configuration.</summary>
public class SiteSettingsOverrideTests
{
    [Fact]
    public void Saved_values_replace_configuration_and_empty_ones_keep_it()
    {
        var config = new DealerOptions { Name = "Car Dealer", Phone = "01204 000000", Tagline = "From config", Email = "config@example.com" };
        var merged = config.WithOverrides(new SiteSettings { Name = "Smith Motors", Phone = "  ", Tagline = null, Email = " sales@example.com " });

        Assert.Equal("Smith Motors", merged.Name);
        Assert.Equal("01204 000000", merged.Phone);       // blank -> configuration
        Assert.Equal("From config", merged.Tagline);       // null -> configuration
        Assert.Equal("sales@example.com", merged.Email);   // trimmed
        Assert.Equal("Car Dealer", config.Name);           // the configuration object isn't changed
    }

    [Fact]
    public void No_saved_settings_returns_a_copy_of_the_configuration()
    {
        var config = new DealerOptions { Name = "Car Dealer" };
        var merged = config.WithOverrides(null);
        Assert.NotSame(config, merged);
        Assert.Equal("Car Dealer", merged.Name);
    }

    [Fact]
    public void Saved_address_keeps_its_line_breaks()
    {
        var merged = new DealerOptions().WithOverrides(new SiteSettings { Address = "1 High St\r\nTestville\r\nTE1 1ST" });
        Assert.Equal(["1 High St", "Testville", "TE1 1ST"], merged.AddressLines);
    }

    [Fact]
    public void Only_web_addresses_become_social_links()
    {
        var d = new DealerOptions { FacebookUrl = "https://facebook.com/smithmotors", InstagramUrl = "javascript:alert(1)", TikTokUrl = "tiktok.com/x" };
        var links = d.SocialLinks;
        Assert.Single(links);
        Assert.Equal("Facebook", links[0].Name);
    }

    [Fact]
    public void About_page_only_exists_with_text_and_splits_into_paragraphs()
    {
        Assert.False(new DealerOptions().HasAboutPage);
        var d = new DealerOptions { AboutText = "First paragraph.\r\n\r\nSecond one." };
        Assert.True(d.HasAboutPage);
        Assert.Equal(["First paragraph.", "Second one."], d.AboutParagraphs);
    }
}

public class ListSortTests
{
    [Theory]
    [InlineData(25, 25)]
    [InlineData(100, 100)]
    [InlineData(7, 15)]
    [InlineData(null, 15)]
    [InlineData(100000, 15)]
    public void Page_size_must_be_one_of_the_offered_sizes(int? requested, int expected) =>
        Assert.Equal(expected, ListSort.NormalizePageSize(requested));

    [Fact]
    public void Sort_by_name_and_id_or_the_display_order()
    {
        var rows = new[] { (Id: 1, Name: "b", Order: 2), (Id: 2, Name: "a", Order: 3), (Id: 3, Name: "c", Order: 1) }.AsQueryable();
        int[] Ids(string? sort) => rows.SortBy(sort, r => r.Name, r => r.Id, q => q.OrderBy(r => r.Order)).Select(r => r.Id).ToArray();

        Assert.Equal([2, 1, 3], Ids("name"));
        Assert.Equal([3, 1, 2], Ids(" NAME_DESC "));
        Assert.Equal([3, 2, 1], Ids("id_desc"));
        Assert.Equal([3, 1, 2], Ids(null));
        Assert.Equal([3, 1, 2], Ids("anything-else"));
    }

    [Fact]
    public void Links_keep_other_filters_and_change_only_what_is_asked()
    {
        var ctx = new DefaultHttpContext();
        ctx.Request.Path = "/admin/cars";
        ctx.Request.QueryString = new QueryString("?status=Sold&page=3&search=golf");

        var url = ctx.Request.WithQuery(("page", null), ("sort", "price"));

        Assert.StartsWith("/admin/cars?", url);
        Assert.Contains("status=Sold", url);
        Assert.Contains("search=golf", url);
        Assert.Contains("sort=price", url);
        Assert.DoesNotContain("page=", url);
    }
}

public class DisplayOrderTests
{
    private sealed class Item(int id, int order) { public int Id = id; public int Order = order; }

    private static List<Item> Five() => Enumerable.Range(1, 5).Select(i => new Item(i, i)).ToList();

    [Fact]
    public void Reorders_one_page_and_numbers_everything_from_one()
    {
        var all = Five();
        // Page 2 of 2-per-page shows items 3 and 4; the user swaps them.
        var ok = DisplayOrder.Apply(all, [4, 3], offset: 2, i => i.Id, (i, o) => i.Order = o);

        Assert.True(ok);
        Assert.Equal([1, 2, 4, 3, 5], all.OrderBy(i => i.Order).Select(i => i.Id));
    }

    [Fact]
    public void Ignores_a_stale_page()
    {
        var all = Five();
        var ok = DisplayOrder.Apply(all, [5, 1], offset: 2, i => i.Id, (i, o) => i.Order = o);

        Assert.False(ok);
        Assert.Equal([1, 2, 3, 4, 5], all.OrderBy(i => i.Order).Select(i => i.Id));
    }
}

public class EnquiryStatusTests
{
    [Fact]
    public void Replying_marks_it_handled_and_records_when()
    {
        var e = new Enquiry();
        Assert.Equal(EnquiryStatus.New, e.Status);
        Assert.False(e.Handled);

        e.SetStatus(EnquiryStatus.FollowUp);
        Assert.True(e.Handled);
        Assert.NotNull(e.ContactedAt);

        var first = e.ContactedAt;
        e.SetStatus(EnquiryStatus.Closed);
        Assert.Equal(first, e.ContactedAt); // keeps the first reply time

        e.SetStatus(EnquiryStatus.New);
        Assert.False(e.Handled);
    }
}
