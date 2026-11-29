using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CarDealer.Web.Models;
using Microsoft.Extensions.Options;

namespace CarDealer.Web.Services.VehicleData;

/// <summary>Fields returned by the DVLA Vehicle Enquiry Service (only the ones we use).</summary>
public record DvlaVehicle(
    string? RegistrationNumber,
    string? Make,
    string? Colour,
    string? FuelType,
    int? EngineCapacity,
    int? YearOfManufacture,
    string? MonthOfFirstRegistration,
    string? EuroStatus,
    int? Co2Emissions,
    string? MotStatus,
    string? MotExpiryDate,
    string? TaxStatus);

public class VehicleDataException(string message) : Exception(message);

/// <summary>DVLA Vehicle Enquiry Service: make, colour, fuel, engine size and year by registration.</summary>
public class DvlaClient(HttpClient http, IOptions<DvlaOptions> options, ILogger<DvlaClient> logger)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public bool IsConfigured => options.Value.IsConfigured;

    /// <summary>Returns null when DVLA has no vehicle with this registration.</summary>
    public async Task<DvlaVehicle?> GetVehicleAsync(string registration, CancellationToken ct = default)
    {
        if (!IsConfigured)
            return null;

        using var request = new HttpRequestMessage(HttpMethod.Post, "vehicles")
        {
            Content = JsonContent.Create(new { registrationNumber = registration }),
        };
        request.Headers.Add("x-api-key", options.Value.ApiKey);

        using var response = await http.SendAsync(request, ct);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;
        if (!response.IsSuccessStatusCode)
        {
            logger.LogWarning("DVLA lookup failed with HTTP {Status}", (int)response.StatusCode);
            throw new VehicleDataException($"DVLA lookup failed (HTTP {(int)response.StatusCode}).");
        }

        return await response.Content.ReadFromJsonAsync<DvlaVehicle>(Json, ct);
    }
}
