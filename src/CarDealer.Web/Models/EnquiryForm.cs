using System.ComponentModel.DataAnnotations;

namespace CarDealer.Web.Models;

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
