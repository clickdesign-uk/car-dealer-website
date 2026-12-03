using System.ComponentModel.DataAnnotations;

namespace CarDealer.Web.Models;

/// <summary>My account → Profile.</summary>
public class CustomerProfileViewModel
{
    [Required(ErrorMessage = "Please enter your name."), StringLength(100), Display(Name = "Full name")]
    public string FullName { get; set; } = "";

    public string? Email { get; set; }

    [Required(ErrorMessage = "Please enter your phone number."), Phone(ErrorMessage = "Please enter a valid phone number."), StringLength(30), Display(Name = "Phone number")]
    public string Phone { get; set; } = "";

    [StringLength(30), Display(Name = "WhatsApp (optional)")]
    public string? WhatsApp { get; set; }

    [StringLength(200)]
    public string? Address { get; set; }

    [StringLength(80)]
    public string? City { get; set; }

    [StringLength(10)]
    public string? Postcode { get; set; }
}

/// <summary>My account → Change password.</summary>
public class CustomerPasswordViewModel
{
    [Required, DataType(DataType.Password), Display(Name = "Current password")]
    public string CurrentPassword { get; set; } = "";

    [Required, DataType(DataType.Password), Display(Name = "New password")]
    [StringLength(200, MinimumLength = AppRoles.MinCustomerPasswordLength, ErrorMessage = "Use at least 8 characters.")]
    public string NewPassword { get; set; } = "";

    [Required, DataType(DataType.Password), Display(Name = "Confirm new password")]
    [Compare(nameof(NewPassword), ErrorMessage = "The passwords don't match.")]
    public string ConfirmPassword { get; set; } = "";
}

public class MyAccountViewModel
{
    public string Tab { get; set; } = "overview";
    public ApplicationUser Customer { get; set; } = new();
    public CustomerProfileViewModel Profile { get; set; } = new();
    public CustomerPasswordViewModel Password { get; set; } = new();
    public List<Car> SavedCars { get; set; } = [];
    public List<Enquiry> Enquiries { get; set; } = [];
}
