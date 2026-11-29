using System.Globalization;
using CarDealer.Web.Models;

namespace CarDealer.Web.Services.VehicleData;

/// <summary>What the admin "Look up" button fills in.</summary>
public class VehicleLookupResult
{
    public string Registration { get; set; } = "";
    public string? Make { get; set; }
    public string? Model { get; set; }
    public string? Colour { get; set; }
    public int? Year { get; set; }
    public int? EngineSizeCc { get; set; }

    /// <summary>Enum number, matching the values in the form's Fuel drop-down.</summary>
    public int? FuelType { get; set; }
    public string? FuelTypeName { get; set; }

    /// <summary>A best guess from fuel type and age - the dealer should check it.</summary>
    public bool? UlezLikely { get; set; }

    public string? MotExpiry { get; set; }
    public List<string> Sources { get; set; } = [];
    public List<string> Warnings { get; set; } = [];
}

/// <summary>Combines DVLA (make, colour, fuel, engine, year) with DVSA (model) for one registration.</summary>
public class VehicleLookupService(DvlaClient dvla, MotHistoryClient mot, ILogger<VehicleLookupService> logger)
{
    public bool IsConfigured => dvla.IsConfigured || mot.IsConfigured;

    public async Task<VehicleLookupResult?> LookupAsync(string registration, CancellationToken ct = default)
    {
        var result = new VehicleLookupResult { Registration = registration };
        DvlaVehicle? d = null;
        MotHistory? m = null;

        try { d = await dvla.GetVehicleAsync(registration, ct); }
        catch (Exception ex) when (ex is VehicleDataException or HttpRequestException or TaskCanceledException)
        {
            logger.LogWarning(ex, "DVLA lookup failed");
            result.Warnings.Add("DVLA lookup failed: " + ex.Message);
        }

        try { m = await mot.GetHistoryAsync(registration, ct); }
        catch (Exception ex) when (ex is VehicleDataException or HttpRequestException or TaskCanceledException)
        {
            logger.LogWarning(ex, "MOT history lookup failed");
            result.Warnings.Add("MOT history lookup failed: " + ex.Message);
        }

        if (d is null && m is null)
            return result.Warnings.Count > 0 ? result : null;

        if (d is not null) result.Sources.Add("DVLA");
        if (m is not null) result.Sources.Add("DVSA MOT history");

        result.Make = TidyName(d?.Make ?? m?.Make);
        result.Model = TidyName(m?.Model);
        result.Colour = TidyName(d?.Colour ?? m?.PrimaryColour);
        result.EngineSizeCc = d?.EngineCapacity ?? m?.EngineSize;
        result.Year = d?.YearOfManufacture ?? m?.ManufactureDate?.Year ?? m?.FirstUsedDate?.Year;

        var fuel = MapFuel(d?.FuelType ?? m?.FuelType);
        result.FuelType = fuel is null ? null : (int)fuel.Value;
        result.FuelTypeName = fuel?.DisplayName();
        result.UlezLikely = EstimateUlez(fuel, result.Year, d?.EuroStatus);
        result.MotExpiry = (m?.CurrentExpiry?.ToString("d MMM yyyy", CultureInfo.GetCultureInfo("en-GB")))
                           ?? d?.MotExpiryDate;

        if (result.Model is null)
            result.Warnings.Add("DVLA doesn't supply the model. Set up the DVSA MOT History API to fill it in, or type it.");
        return result;
    }

    private static readonly HashSet<string> KeepUpperCase =
        new(StringComparer.OrdinalIgnoreCase) { "BMW", "MG", "DS", "BYD", "GWM", "KGM", "LEVC", "GTI", "TDI", "TSI", "AMG", "GT", "RS", "ST", "SE", "SEL", "SRI", "EV", "UK" };

    /// <summary>"FORD" → "Ford", "MERCEDES-BENZ" → "Mercedes-Benz", "BMW" stays "BMW".</summary>
    public static string? TidyName(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;
        var words = value.Trim().ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var text = CultureInfo.GetCultureInfo("en-GB").TextInfo;
        return string.Join(' ', words.Select(w => KeepUpperCase.Contains(w) ? w.ToUpperInvariant() : text.ToTitleCase(w)));
    }

    /// <summary>Maps DVLA/DVSA fuel names ("PETROL", "HYBRID ELECTRIC", "ELECTRICITY"...) to our fuel types.</summary>
    public static FuelType? MapFuel(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;
        var v = value.Trim().ToUpperInvariant();
        if (v.Contains("PLUG")) return Models.FuelType.PluginHybrid;
        if (v.Contains("HYBRID") || (v.Contains("ELECTRIC") && (v.Contains("PETROL") || v.Contains("DIESEL"))))
            return Models.FuelType.Hybrid;
        if (v.Contains("ELECTRIC")) return Models.FuelType.Electric;
        if (v.Contains("PETROL")) return Models.FuelType.Petrol;
        if (v.Contains("DIESEL") || v == "HEAVY OIL") return Models.FuelType.Diesel;
        return Models.FuelType.Other;
    }

    /// <summary>
    /// Rough London ULEZ guess: petrol Euro 4 (most cars from 2006), diesel Euro 6 (most from late 2015),
    /// electric and hybrids yes. Uses the DVLA Euro status when given. Returns null when unsure.
    /// </summary>
    public static bool? EstimateUlez(FuelType? fuel, int? year, string? euroStatus)
    {
        var euro = ParseEuro(euroStatus);
        switch (fuel)
        {
            case Models.FuelType.Electric:
                return true;
            case Models.FuelType.Petrol:
            case Models.FuelType.Hybrid:
            case Models.FuelType.PluginHybrid:
                if (euro is int pe) return pe >= 4;
                return year is int py ? (py >= 2006 ? true : null) : null;
            case Models.FuelType.Diesel:
                if (euro is int de) return de >= 6;
                return year is int dy ? (dy >= 2016 ? true : dy < 2015 ? false : null) : null;
            default:
                return null;
        }
    }

    private static int? ParseEuro(string? s)
    {
        if (string.IsNullOrWhiteSpace(s))
            return null;
        var digits = new string(s.Where(char.IsDigit).Take(1).ToArray());
        return int.TryParse(digits, out var n) ? n : null;
    }
}
