using System.ComponentModel.DataAnnotations;

namespace CarDealer.Web.Models;

/// <summary>Form for a dealer's or private seller's own details.</summary>
public class SellerProfileForm
{
    [Required, StringLength(120)]
    [Display(Name = "Name shown on the site")]
    public string Name { get; set; } = "";

    [Required, EmailAddress, StringLength(256)]
    [Display(Name = "Email for enquiries")]
    public string Email { get; set; } = "";

    [Phone, StringLength(30)]
    public string? Phone { get; set; }

    [Display(Name = "Show my phone number on adverts")]
    public bool ShowPhone { get; set; } = true;

    [StringLength(30)]
    public string? WhatsApp { get; set; }

    [StringLength(300)]
    public string? Address { get; set; }

    [Required, StringLength(10)]
    public string Postcode { get; set; } = "";

    [StringLength(300)]
    [Display(Name = "Opening hours")]
    public string? OpeningHours { get; set; }

    [StringLength(1000)]
    [Display(Name = "About us")]
    public string? About { get; set; }

    [StringLength(200), Url]
    public string? Website { get; set; }
}

/// <summary>Sign-up form for private sellers ("Sell your car") and dealers ("List your dealership").</summary>
public class SellerSignupForm
{
    public SellerType Type { get; set; }

    [Required(ErrorMessage = "Please enter a name."), StringLength(120)]
    public string Name { get; set; } = "";

    [Required(ErrorMessage = "Please enter your email."), EmailAddress, StringLength(256)]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Please enter a phone number."), Phone, StringLength(30)]
    public string Phone { get; set; } = "";

    [Required(ErrorMessage = "Please enter your postcode."), StringLength(10)]
    public string Postcode { get; set; } = "";

    [StringLength(300)]
    public string? Address { get; set; }

    [StringLength(200), Url]
    public string? Website { get; set; }

    [Required, DataType(DataType.Password)]
    [StringLength(200, MinimumLength = AppRoles.MinStaffPasswordLength, ErrorMessage = "Use at least {2} characters.")]
    public string Password { get; set; } = "";

    [Range(typeof(bool), "true", "true", ErrorMessage = "Please accept the terms to continue.")]
    [Display(Name = "I agree to the terms")]
    public bool AcceptTerms { get; set; }

    /// <summary>Hidden honeypot field.</summary>
    public string? Website2 { get; set; }
}
