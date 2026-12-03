using CarDealer.Web.Models;

namespace CarDealer.Web.Data;

/// <summary>Starting content: a standard equipment list (always), and example reviews (sample data only).</summary>
public static class ContentSeed
{
    public static readonly (string Name, string Icon, FeatureGroup Group)[] DefaultFeatures =
    [
        ("ABS", "bi-disc", FeatureGroup.Safety),
        ("Airbags", "bi-shield-check", FeatureGroup.Safety),
        ("Traction Control", "bi-sign-turn-slight-right", FeatureGroup.Safety),
        ("Rear Camera", "bi-camera-video", FeatureGroup.Safety),
        ("Parking Sensors", "bi-broadcast", FeatureGroup.Safety),
        ("Air Conditioning", "bi-snow", FeatureGroup.Comfort),
        ("Power Steering", "bi-life-preserver", FeatureGroup.Comfort),
        ("Electric Windows", "bi-window", FeatureGroup.Comfort),
        ("Cruise Control", "bi-speedometer2", FeatureGroup.Comfort),
        ("Keyless Entry", "bi-key", FeatureGroup.Comfort),
        ("Push Start", "bi-power", FeatureGroup.Comfort),
        ("Heated Seats", "bi-thermometer-sun", FeatureGroup.Comfort),
        ("Sat Nav", "bi-geo-alt", FeatureGroup.Technology),
        ("Bluetooth", "bi-bluetooth", FeatureGroup.Technology),
        ("Android Auto", "bi-android2", FeatureGroup.Technology),
        ("Apple CarPlay", "bi-apple", FeatureGroup.Technology),
        ("DAB Radio", "bi-broadcast-pin", FeatureGroup.Technology),
        ("Sunroof", "bi-brightness-high", FeatureGroup.Exterior),
        ("Alloy Wheels", "bi-gear-wide", FeatureGroup.Exterior),
        ("Tow Bar", "bi-link-45deg", FeatureGroup.Exterior),
        ("Leather Seats", "bi-person-workspace", FeatureGroup.Interior),
    ];

    /// <summary>Adds the standard equipment list once, when there are no features yet.</summary>
    public static void EnsureDefaultFeatures(AppDbContext db)
    {
        if (db.Features.Any())
            return;
        var order = 0;
        foreach (var (name, icon, group) in DefaultFeatures)
            db.Features.Add(new Feature { Name = name, Icon = icon, Group = group, SortOrder = ++order });
        db.SaveChanges();
    }

    /// <summary>Example reviews while developing / on the demo, so the home page section can be seen.</summary>
    public static void AddSampleTestimonials(AppDbContext db)
    {
        if (db.Testimonials.Any())
            return;
        db.Testimonials.AddRange(
            new Testimonial { CustomerName = "Example customer A", CustomerTitle = "Bought a Ford Puma", Content = "Smooth process from the first enquiry to collection. The full MOT history gave me real confidence.", Rating = 5, SortOrder = 1 },
            new Testimonial { CustomerName = "Example customer B", CustomerTitle = "Bought a Volkswagen Golf", Content = "Clear pricing and no pressure. Highly recommended for anyone buying their first car.", Rating = 5, SortOrder = 2 },
            new Testimonial { CustomerName = "Example customer C", CustomerTitle = "Bought a BMW 3 Series", Content = "Great choice of cars and the team answered every question honestly. Would buy from them again.", Rating = 4, SortOrder = 3 });
        db.SaveChanges();
    }

    /// <summary>A neutral starting text for the About page; the dealer edits and saves it in the admin.</summary>
    public const string StarterAboutText =
        "We're an independent used car dealership. We keep things simple: good cars, described honestly, at a fair price.\n\n" +
        "Every car is listed with its full specification, photos and MOT history, so you know what you're looking at before you visit. " +
        "Our team is happy to answer questions, arrange a viewing or test drive, and help with part exchange.\n\n" +
        "Come and see us, or send a message and we'll get straight back to you.";

    public static readonly AboutHighlight[] StarterHighlights =
    [
        new("bi-clipboard2-check", "Full MOT history", "On every car's page, from the DVSA."),
        new("bi-cash-coin", "Fair prices", "Clear pricing with no hidden fees."),
        new("bi-tree", "ULEZ info", "We show which cars are compliant."),
        new("bi-people", "Local team", "Friendly help before and after you buy."),
    ];

    /// <summary>Example opening times, social links and About page while developing / on the demo. Real sites write their own.</summary>
    public static void AddSampleSettings(AppDbContext db, DealerOptions config)
    {
        if (db.SiteSettings.Any())
            return;
        db.SiteSettings.Add(new SiteSettings
        {
            OpeningHours = string.IsNullOrWhiteSpace(config.OpeningHours) ? "Mon-Fri: 9am-6pm\nSat: 9am-5pm\nSun: 10am-4pm" : null,
            FacebookUrl = config.FacebookUrl is null ? "https://www.facebook.com/" : null,
            InstagramUrl = config.InstagramUrl is null ? "https://www.instagram.com/" : null,
            YouTubeUrl = config.YouTubeUrl is null ? "https://www.youtube.com/" : null,
            AboutText = config.HasAboutPage ? null : StarterAboutText,
            AboutHighlights = AboutHighlight.ToJson(StarterHighlights),
        });
        db.SaveChanges();
    }
}
