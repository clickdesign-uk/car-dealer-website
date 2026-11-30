using System.ComponentModel.DataAnnotations;

namespace CarDealer.Web.Models;

/// <summary>A message from a buyer, about a specific car or general.</summary>
public class Enquiry
{
    public int Id { get; set; }

    public int? CarId { get; set; }
    public Car? Car { get; set; }

    /// <summary>Marketplace: the seller this enquiry is for. Empty = the site owner.</summary>
    public int? SellerId { get; set; }
    public Seller? Seller { get; set; }

    /// <summary>Copy of the car title at the time, so it still makes sense if the car is deleted.</summary>
    [StringLength(200)]
    public string? CarTitle { get; set; }

    [Required, StringLength(100)]
    public string Name { get; set; } = "";

    [Required, StringLength(256)]
    public string Email { get; set; } = "";

    [StringLength(30)]
    public string? Phone { get; set; }

    [Required, StringLength(2000)]
    public string Message { get; set; } = "";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>Ticked by the dealer once they've replied.</summary>
    public bool Handled { get; set; }

    public bool EmailSent { get; set; }
}

/// <summary>What the public enquiry form posts.</summary>
public class EnquiryForm
{
    public int? CarId { get; set; }

    /// <summary>Set when sent from a dealer's page.</summary>
    public int? SellerId { get; set; }

    [Required(ErrorMessage = "Please enter your name."), StringLength(100)]
    public string Name { get; set; } = "";

    [Required(ErrorMessage = "Please enter your email."), EmailAddress(ErrorMessage = "Please enter a valid email."), StringLength(256)]
    [Display(Name = "Email")]
    public string Email { get; set; } = "";

    [Phone(ErrorMessage = "Please enter a valid phone number."), StringLength(30)]
    [Display(Name = "Phone (optional)")]
    public string? Phone { get; set; }

    [Required(ErrorMessage = "Please enter a message."), StringLength(2000)]
    public string Message { get; set; } = "";

    /// <summary>Hidden "honeypot" field: people never see it, spam bots fill it in.</summary>
    public string? Website { get; set; }
}
