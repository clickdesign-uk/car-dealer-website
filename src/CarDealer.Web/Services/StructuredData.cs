using System.Text.Json;
using CarDealer.Web.Models;

namespace CarDealer.Web.Services;

/// <summary>Builds schema.org JSON-LD so Google understands car pages (price, mileage, fuel...).</summary>
public static class StructuredData
{
    public static string ForCar(Car car, string pageUrl, IEnumerable<string> imageUrls, string dealerName)
    {
        var data = new Dictionary<string, object?>
        {
            ["@context"] = "https://schema.org",
            ["@type"] = "Car",
            ["name"] = car.Title,
            ["url"] = pageUrl,
            ["brand"] = new Dictionary<string, object?> { ["@type"] = "Brand", ["name"] = car.Make },
            ["model"] = car.Model,
            ["vehicleModelDate"] = car.Year.ToString(),
            ["mileageFromOdometer"] = new Dictionary<string, object?>
            {
                ["@type"] = "QuantitativeValue", ["value"] = car.Mileage, ["unitCode"] = "SMI",
            },
            ["fuelType"] = car.FuelType.DisplayName(),
            ["vehicleTransmission"] = car.Transmission.DisplayName(),
            ["bodyType"] = car.BodyType.DisplayName(),
            ["itemCondition"] = "https://schema.org/UsedCondition",
            ["offers"] = new Dictionary<string, object?>
            {
                ["@type"] = "Offer",
                ["price"] = car.Price,
                ["priceCurrency"] = "GBP",
                ["availability"] = car.Status switch
                {
                    CarStatus.Sold => "https://schema.org/SoldOut",
                    CarStatus.Reserved => "https://schema.org/LimitedAvailability",
                    _ => "https://schema.org/InStock",
                },
                ["url"] = pageUrl,
                ["seller"] = new Dictionary<string, object?> { ["@type"] = "AutoDealer", ["name"] = dealerName },
            },
        };

        var images = imageUrls.ToList();
        if (images.Count > 0) data["image"] = images;
        if (!string.IsNullOrWhiteSpace(car.Variant)) data["vehicleConfiguration"] = car.Variant;
        if (!string.IsNullOrWhiteSpace(car.Colour)) data["color"] = car.Colour;
        if (car.Doors is int doors) data["numberOfDoors"] = doors;
        if (car.Seats is int seats) data["seatingCapacity"] = seats;
        if (car.PreviousOwners is int owners) data["numberOfPreviousOwners"] = owners;
        if (car.EngineSizeCc is int cc && cc > 0)
        {
            data["vehicleEngine"] = new Dictionary<string, object?>
            {
                ["@type"] = "EngineSpecification",
                ["engineDisplacement"] = new Dictionary<string, object?>
                {
                    ["@type"] = "QuantitativeValue", ["value"] = cc, ["unitCode"] = "CMQ",
                },
            };
        }

        // The default encoder escapes <, > and & so the JSON can't break out of the <script> tag.
        return JsonSerializer.Serialize(data);
    }
}
