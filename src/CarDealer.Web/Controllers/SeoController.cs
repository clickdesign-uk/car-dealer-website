using System.Text;
using System.Xml.Linq;
using CarDealer.Web.Data;
using CarDealer.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CarDealer.Web.Controllers;

public class SeoController(AppDbContext db, SiteUrl siteUrl, IOptions<CarDealer.Web.Models.DemoOptions> demo) : Controller
{
    // GET /sitemap.xml - every page Google should know about.
    [HttpGet("/sitemap.xml")]
    [ResponseCache(Duration = 3600)]
    public async Task<IActionResult> Sitemap()
    {
        var baseUrl = siteUrl.Base(Request);
        XNamespace ns = "http://www.sitemaps.org/schemas/sitemap/0.9";

        var cars = await CarQuery.Listed(db.Cars.AsNoTracking())
            .OrderByDescending(c => c.UpdatedAt)
            .Select(c => new { c.Id, c.Year, c.Make, c.Model, c.Variant, c.UpdatedAt })
            .ToListAsync();

        XElement MakeUrl(string path, DateTime? modified = null) => new(ns + "url",
            new XElement(ns + "loc", baseUrl + path),
            modified is null ? null : new XElement(ns + "lastmod", modified.Value.ToString("yyyy-MM-dd")));

        var urls = new List<XElement> { MakeUrl("/"), MakeUrl("/cars"), MakeUrl("/contact") };
        foreach (var c in cars)
        {
            var slug = new Models.Car { Year = c.Year, Make = c.Make, Model = c.Model, Variant = c.Variant }.Slug;
            urls.Add(MakeUrl($"/cars/{c.Id}/{slug}", c.UpdatedAt));
        }

        var doc = new XDocument(new XDeclaration("1.0", "utf-8", null), new XElement(ns + "urlset", urls));
        return Content(doc.Declaration + "\n" + doc.Root, "application/xml", Encoding.UTF8);
    }

    // GET /robots.txt - keep the admin area out of search engines.
    [HttpGet("/robots.txt")]
    [ResponseCache(Duration = 3600)]
    public IActionResult Robots()
    {
        if (demo.Value.Enabled)
            return Content("# Demo site: sample cars only, please don't index.\nUser-agent: *\nDisallow: /\n", "text/plain", Encoding.UTF8);

        var text = "User-agent: *\nDisallow: /admin\nDisallow: /contact/thanks\n\nSitemap: " + siteUrl.Base(Request) + "/sitemap.xml\n";
        return Content(text, "text/plain", Encoding.UTF8);
    }
}
