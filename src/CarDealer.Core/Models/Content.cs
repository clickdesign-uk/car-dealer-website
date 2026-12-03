using System.ComponentModel.DataAnnotations;

namespace CarDealer.Core.Models;

public enum FeatureGroup
{
    Safety = 1,
    Comfort = 2,
    Technology = 3,
    Exterior = 4,
    Interior = 5
}

/// <summary>A piece of equipment a car can have (e.g. "Heated seats"), managed in the admin.</summary>
public class Feature
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Please enter a name."), StringLength(80)]
    public string Name { get; set; } = "";

    /// <summary>Bootstrap icon class, e.g. "bi-snow".</summary>
    [StringLength(60)]
    public string? Icon { get; set; }

    public FeatureGroup Group { get; set; } = FeatureGroup.Comfort;

    public int SortOrder { get; set; }

    /// <summary>Hidden features can't be ticked on new cars and aren't shown on the website.</summary>
    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public List<CarFeature> Cars { get; set; } = [];
}

public class CarFeature
{
    public int CarId { get; set; }
    public Car? Car { get; set; }

    public int FeatureId { get; set; }
    public Feature? Feature { get; set; }
}

/// <summary>A customer review shown on the home page.</summary>
public class Testimonial
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Please enter the customer's name."), StringLength(100), Display(Name = "Customer name")]
    public string CustomerName { get; set; } = "";

    /// <summary>e.g. "Bought a 2019 Ford Focus" or a town.</summary>
    [StringLength(120), Display(Name = "Line under the name")]
    public string? CustomerTitle { get; set; }

    [Required(ErrorMessage = "Please enter the review."), StringLength(1000), Display(Name = "Review")]
    public string Content { get; set; } = "";

    [Range(1, 5)]
    public int Rating { get; set; } = 5;

    [Display(Name = "Show on the website")]
    public bool IsActive { get; set; } = true;

    public int SortOrder { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public enum EnquiryStatus
{
    New = 1,
    Contacted = 2,
    [Display(Name = "Follow-up")] FollowUp = 3,
    Interested = 4,
    [Display(Name = "Sold to them")] Converted = 5,
    Closed = 6
}

/// <summary>An internal note on an enquiry (not seen by the buyer).</summary>
public class EnquiryNote
{
    public int Id { get; set; }

    public int EnquiryId { get; set; }
    public Enquiry? Enquiry { get; set; }

    [Required, StringLength(2000)]
    public string Note { get; set; } = "";

    [StringLength(256)]
    public string AuthorName { get; set; } = "";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Website text and contact details edited on the admin Settings page (one row).
/// Anything left empty falls back to the "Dealer" configuration section.
/// </summary>
public class SiteSettings
{
    public int Id { get; set; }

    [StringLength(100)] public string? Name { get; set; }
    [StringLength(200)] public string? Tagline { get; set; }
    [StringLength(30)] public string? Phone { get; set; }
    [StringLength(256)] public string? Email { get; set; }
    [StringLength(30)] public string? WhatsApp { get; set; }
    [StringLength(500)] public string? Address { get; set; }
    [StringLength(500)] public string? OpeningHours { get; set; }
    [StringLength(500)] public string? MapUrl { get; set; }
    [StringLength(10)] public string? PrimaryColour { get; set; }
    [StringLength(1000)] public string? FcaStatement { get; set; }

    [StringLength(150)] public string? BannerTitle { get; set; }
    [StringLength(300)] public string? BannerSubtitle { get; set; }

    [StringLength(150)] public string? MetaTitle { get; set; }
    [StringLength(300)] public string? MetaDescription { get; set; }
    [StringLength(300)] public string? MetaKeywords { get; set; }
    [StringLength(200)] public string? GoogleSiteVerification { get; set; }

    [StringLength(300)] public string? FacebookUrl { get; set; }
    [StringLength(300)] public string? InstagramUrl { get; set; }
    [StringLength(300)] public string? TwitterUrl { get; set; }
    [StringLength(300)] public string? YouTubeUrl { get; set; }
    [StringLength(300)] public string? TikTokUrl { get; set; }
    [StringLength(300)] public string? LinkedInUrl { get; set; }

    [StringLength(600)] public string? FooterAbout { get; set; }
    [StringLength(200)] public string? FooterCopyright { get; set; }

    [StringLength(150)] public string? AboutTitle { get; set; }
    public string? AboutText { get; set; }
    /// <summary>The cards beside the About text, as JSON (see AboutHighlight).</summary>
    public string? AboutHighlights { get; set; }

    public DateTime? UpdatedAt { get; set; }
    [StringLength(256)] public string? UpdatedBy { get; set; }
}
