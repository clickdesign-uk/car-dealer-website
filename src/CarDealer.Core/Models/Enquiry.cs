using System.ComponentModel.DataAnnotations;

namespace CarDealer.Core.Models;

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

    /// <summary>Ticked by the dealer once they've replied. Kept in step with <see cref="Status"/>: anything but New counts as handled.</summary>
    public bool Handled { get; set; }

    public bool EmailSent { get; set; }

    /// <summary>Where the dealer is with this buyer.</summary>
    public EnquiryStatus Status { get; set; } = EnquiryStatus.New;

    /// <summary>When the status last changed from New (first reply).</summary>
    public DateTime? ContactedAt { get; set; }

    /// <summary>Set when the buyer was signed in to their account.</summary>
    public int? CustomerId { get; set; }
    public ApplicationUser? Customer { get; set; }

    public List<EnquiryNote> Notes { get; set; } = [];

    /// <summary>Changes the status and keeps <see cref="Handled"/> in step.</summary>
    public void SetStatus(EnquiryStatus status)
    {
        if (status != EnquiryStatus.New)
            ContactedAt ??= DateTime.UtcNow;
        Status = status;
        Handled = status != EnquiryStatus.New;
    }
}
