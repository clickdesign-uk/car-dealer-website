using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace CarDealer.Web.Models;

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
    Sold
}

public static class EnumExtensions
{
    /// <summary>Uses [Display(Name = ...)] when present, otherwise the enum name.</summary>
    public static string DisplayName(this Enum value) =>
        value.GetType().GetMember(value.ToString()).FirstOrDefault()
            ?.GetCustomAttribute<DisplayAttribute>()?.GetName()
        ?? value.ToString();
}
