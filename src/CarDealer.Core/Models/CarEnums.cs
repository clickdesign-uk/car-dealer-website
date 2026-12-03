using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace CarDealer.Core.Models;

public enum FuelType
{
    Petrol,
    Diesel,
    Hybrid,
    [Display(Name = "Plug-in hybrid")] PluginHybrid,
    Electric,
    Other
}

public enum Transmission
{
    Manual,
    Automatic
}

public enum BodyType
{
    Hatchback,
    Saloon,
    Estate,
    SUV,
    Coupe,
    Convertible,
    MPV,
    Pickup,
    Van,
    Other
}

public enum CarStatus
{
    /// <summary>Not visible on the website yet.</summary>
    Draft,
    Available,
    Reserved,
    Sold,
    /// <summary>Marketplace: a private seller's advert waiting for the owner's approval.</summary>
    [Display(Name = "Waiting for approval")] Pending,
    /// <summary>Marketplace: sent back to the seller with a note.</summary>
    [Display(Name = "Needs changes")] Rejected
}

public enum SellerType
{
    Dealer,
    [Display(Name = "Private seller")] Private
}

public enum SellerStatus
{
    /// <summary>Dealer has applied; their cars aren't shown yet.</summary>
    [Display(Name = "Waiting for approval")] Pending,
    Approved,
    /// <summary>Can't log in and their cars are hidden.</summary>
    Suspended
}

public static class EnumExtensions
{
    /// <summary>Uses [Display(Name = ...)] when present, otherwise the enum name.</summary>
    public static string DisplayName(this Enum value) =>
        value.GetType().GetMember(value.ToString()).FirstOrDefault()
            ?.GetCustomAttribute<DisplayAttribute>()?.GetName()
        ?? value.ToString();
}
