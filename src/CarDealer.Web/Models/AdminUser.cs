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

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? LastLoginAt { get; set; }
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
