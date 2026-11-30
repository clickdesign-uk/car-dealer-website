using System.ComponentModel.DataAnnotations;

namespace CarDealer.Web.Models;

/// <summary>A person who can log in to the dealer admin area.</summary>
public class AdminUser
{
    public int Id { get; set; }

    /// <summary>Stored lower case.</summary>
    [Required, StringLength(256), EmailAddress]
    public string Email { get; set; } = "";

    [Required, StringLength(500)]
    public string PasswordHash { get; set; } = "";

    /// <summary>Changes when the password changes, which signs out every other session for this login.</summary>
    [Required, StringLength(64)]
    public string SecurityStamp { get; set; } = Guid.NewGuid().ToString("N");

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? LastLoginAt { get; set; }

    /// <summary>Marketplace: the dealer or private seller this login belongs to. Empty = site owner / staff.</summary>
    public int? SellerId { get; set; }
    public Seller? Seller { get; set; }
}

public class LoginViewModel
{
    [Required, EmailAddress]
    public string Email { get; set; } = "";

    [Required, DataType(DataType.Password)]
    public string Password { get; set; } = "";

    [Display(Name = "Keep me logged in")]
    public bool RememberMe { get; set; }

    public string? ReturnUrl { get; set; }
}

public class ChangePasswordViewModel
{
    [Required, DataType(DataType.Password), Display(Name = "Current password")]
    public string CurrentPassword { get; set; } = "";

    [Required, DataType(DataType.Password), Display(Name = "New password")]
    [StringLength(200, MinimumLength = 12, ErrorMessage = "Use at least 12 characters.")]
    public string NewPassword { get; set; } = "";

    [Required, DataType(DataType.Password), Display(Name = "Confirm new password")]
    [Compare(nameof(NewPassword), ErrorMessage = "The passwords don't match.")]
    public string ConfirmPassword { get; set; } = "";
}

public class NewStaffViewModel
{
    [Required, EmailAddress, StringLength(256)]
    public string Email { get; set; } = "";

    [Required, DataType(DataType.Password), Display(Name = "Temporary password")]
    [StringLength(200, MinimumLength = 12, ErrorMessage = "Use at least 12 characters.")]
    public string Password { get; set; } = "";
}
