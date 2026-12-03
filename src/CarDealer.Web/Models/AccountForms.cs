using System.ComponentModel.DataAnnotations;

namespace CarDealer.Web.Models;

/// <summary>Admin "Change password" form (staff and administrators).</summary>
public class ChangePasswordViewModel
{
    [Required, DataType(DataType.Password), Display(Name = "Current password")]
    public string CurrentPassword { get; set; } = "";

    [Required, DataType(DataType.Password), Display(Name = "New password")]
    [StringLength(200, MinimumLength = AppRoles.MinStaffPasswordLength, ErrorMessage = "Use at least {2} characters.")]
    public string NewPassword { get; set; } = "";

    [Required, DataType(DataType.Password), Display(Name = "Confirm new password")]
    [Compare(nameof(NewPassword), ErrorMessage = "The passwords don't match.")]
    public string ConfirmPassword { get; set; } = "";
}

/// <summary>"Add a login" form on the Staff logins page.</summary>
public class NewStaffViewModel
{
    [StringLength(100), Display(Name = "Name")]
    public string? FullName { get; set; }

    [Display(Name = "Administrator")]
    public bool IsAdmin { get; set; }

    [Required, EmailAddress, StringLength(256)]
    public string Email { get; set; } = "";

    [Required, DataType(DataType.Password), Display(Name = "Temporary password")]
    [StringLength(200, MinimumLength = AppRoles.MinStaffPasswordLength, ErrorMessage = "Use at least {2} characters.")]
    public string Password { get; set; } = "";
}
