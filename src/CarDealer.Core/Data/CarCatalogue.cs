using System.Globalization;
using CarDealer.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace CarDealer.Core.Data;

/// <summary>The brand / model / variant list behind the dropdowns. Cars store the names as text.</summary>
public static class CarCatalogue
{
    /// <summary>Common makes on UK forecourts, so the dropdowns are useful from the first car.</summary>
    private static readonly Dictionary<string, Dictionary<string, string[]>> UkCatalogue = new()
    {
        ["Ford"] = new() { ["Fiesta"] = ["Trend", "Titanium", "ST-Line"], ["Focus"] = ["Titanium", "ST-Line", "ST"], ["Puma"] = ["Titanium", "ST-Line"], ["Kuga"] = ["Titanium", "ST-Line X"], ["Ranger"] = ["XLT", "Wildtrak", "Raptor"], ["Transit Custom"] = ["Trend", "Limited"] },
        ["Vauxhall"] = new() { ["Corsa"] = ["Design", "SE", "GS"], ["Astra"] = ["Design", "GS", "Ultimate"], ["Mokka"] = ["Design", "GS"] },
        ["Volkswagen"] = new() { ["Polo"] = ["Life", "Match", "R-Line"], ["Golf"] = ["Life", "Style", "R-Line", "GTI"], ["Tiguan"] = ["Life", "Elegance", "R-Line"], ["Transporter"] = ["Startline", "Highline"] },
        ["Toyota"] = new() { ["Yaris"] = ["Icon", "Design", "GR Sport"], ["Corolla"] = ["Icon", "Design", "Excel", "GR Sport"], ["RAV4"] = ["Icon", "Design", "Excel"], ["Hilux"] = ["Active", "Invincible", "Invincible X"] },
        ["BMW"] = new() { ["1 Series"] = ["Sport", "M Sport"], ["3 Series"] = ["320i M Sport", "330e M Sport"], ["X3"] = ["xDrive20d M Sport"], ["X5"] = ["xDrive40i M Sport"] },
        ["Mercedes-Benz"] = new() { ["A-Class"] = ["A180 AMG Line", "A200 AMG Line"], ["C-Class"] = ["C200 AMG Line", "C300e AMG Line"], ["GLC"] = ["220d AMG Line"], ["GLE"] = ["450 AMG Line"] },
        ["Audi"] = new() { ["A3"] = ["Sport", "S line"], ["A4"] = ["Sport", "S line"], ["Q5"] = ["S line", "Black Edition"] },
        ["Land Rover"] = new() { ["Range Rover Evoque"] = ["S", "R-Dynamic SE"], ["Discovery Sport"] = ["S", "R-Dynamic SE"], ["Defender"] = ["110 X-Dynamic SE"] },
        ["MINI"] = new() { ["Hatch"] = ["Cooper Classic", "Cooper S Sport"], ["Countryman"] = ["Cooper Classic"] },
        ["Nissan"] = new() { ["Qashqai"] = ["Acenta Premium", "N-Connecta", "Tekna"], ["Juke"] = ["N-Connecta", "Tekna"] },
        ["Kia"] = new() { ["Sportage"] = ["3", "GT-Line"], ["Niro"] = ["2", "4"], ["Ceed"] = ["GT-Line"] },
        ["Hyundai"] = new() { ["Tucson"] = ["SE Connect", "Premium", "Ultimate"], ["i10"] = ["Premium"] },
        ["Honda"] = new() { ["Civic"] = ["Sport", "Type R"], ["CR-V"] = ["Elegance", "Advance"] },
        ["Tesla"] = new() { ["Model 3"] = ["Long Range", "Performance"], ["Model Y"] = ["Long Range", "Performance"] },
        ["Isuzu"] = new() { ["D-Max"] = ["DL20", "V-Cross"] },
    };

    /// <summary>First start: adds the standard UK list, then everything already used by existing cars.</summary>
    public static async Task EnsureSeededAsync(AppDbContext db)
    {
        if (await db.CarBrands.AnyAsync())
            return;
        var order = 0;
        foreach (var (brand, models) in UkCatalogue)
        {
            db.CarBrands.Add(new CarBrand
            {
                Name = brand, SortOrder = ++order,
                Models = models.Select(m => new CarModel
                {
                    Name = m.Key, Variants = m.Value.Select(v => new CarVariant { Name = v }).ToList(),
                }).ToList(),
            });
        }
        await db.SaveChangesAsync();
        await AddMissingAsync(db, await db.Cars.AsNoTracking().ToListAsync());
    }

    /// <summary>Adds any brand, model or variant these cars use that isn't in the list yet.</summary>
    public static async Task AddMissingAsync(AppDbContext db, IEnumerable<Car> cars)
    {
        var names = cars.Select(c => (Make: c.Make.Trim(), Model: c.Model.Trim(), Variant: c.Variant?.Trim()))
            .Where(c => c.Make.Length > 0 && c.Model.Length > 0).Distinct().ToList();
        if (names.Count == 0)
            return;

        var makes = names.Select(n => n.Make).Distinct().ToList();
        var brands = await db.CarBrands.Include(b => b.Models).ThenInclude(m => m.Variants)
            .Where(b => makes.Contains(b.Name)).AsSplitQuery().ToListAsync();
        var order = await db.CarBrands.MaxAsync(b => (int?)b.SortOrder) ?? 0;
        foreach (var n in names)
        {
            var brand = brands.FirstOrDefault(b => Same(b.Name, n.Make));
            if (brand is null)
            {
                brand = new CarBrand { Name = n.Make, SortOrder = ++order };
                brands.Add(brand);
                db.CarBrands.Add(brand);
            }
            var model = brand.Models.FirstOrDefault(m => Same(m.Name, n.Model));
            if (model is null)
                brand.Models.Add(model = new CarModel { Name = n.Model });
            if (!string.IsNullOrEmpty(n.Variant) && !model.Variants.Any(v => Same(v.Name, n.Variant)))
                model.Variants.Add(new CarVariant { Name = n.Variant });
        }
        await db.SaveChangesAsync();
    }

    // Same rules as the database: names that differ only by case or accents are one brand.
    private static bool Same(string a, string b) => string.Compare(a, b, CultureInfo.InvariantCulture, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) == 0;
}
