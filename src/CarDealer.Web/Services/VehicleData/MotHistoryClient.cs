using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using CarDealer.Web.Models;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace CarDealer.Web.Services.VehicleData;

/// <summary>DVSA MOT History API (OAuth client credentials + API key). Results are cached for 12 hours.</summary>
public class MotHistoryClient(HttpClient http, IOptions<DvsaOptions> options, IMemoryCache cache, ILogger<MotHistoryClient> logger)
{
    private const string TokenCacheKey = "dvsa:token";
    private static readonly TimeSpan HistoryCacheTime = TimeSpan.FromHours(12);

    public bool IsConfigured => options.Value.IsConfigured;

    /// <summary>Returns null if the API isn't set up or DVSA has no MOT record for this registration.</summary>
    public async Task<MotHistory?> GetHistoryAsync(string registration, CancellationToken ct = default)
    {
        if (!IsConfigured || string.IsNullOrWhiteSpace(registration))
            return null;

        var key = "dvsa:mot:" + registration;
        if (cache.TryGetValue(key, out MotHistory? cached))
            return cached;

        var history = await FetchAsync(registration, ct);
        cache.Set(key, history, HistoryCacheTime);
        return history;
    }

    private async Task<MotHistory?> FetchAsync(string registration, CancellationToken ct)
    {
        var token = await GetTokenAsync(ct);

        using var request = new HttpRequestMessage(HttpMethod.Get, "registration/" + Uri.EscapeDataString(registration));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Headers.Add("X-API-Key", options.Value.ApiKey);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        using var response = await http.SendAsync(request, ct);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;
        if (response.StatusCode == HttpStatusCode.Unauthorized)
            cache.Remove(TokenCacheKey); // token may have been revoked; get a new one next time
        if (!response.IsSuccessStatusCode)
        {
            logger.LogWarning("MOT history lookup failed with HTTP {Status}", (int)response.StatusCode);
            throw new VehicleDataException($"MOT history lookup failed (HTTP {(int)response.StatusCode}).");
        }

        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
        return MotHistory.Parse(doc.RootElement);
    }

    private async Task<string> GetTokenAsync(CancellationToken ct)
    {
        if (cache.TryGetValue(TokenCacheKey, out string? existing) && existing is not null)
            return existing;

        var o = options.Value;
        using var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "client_credentials",
            ["client_id"] = o.ClientId!,
            ["client_secret"] = o.ClientSecret!,
            ["scope"] = o.Scope,
        });
        using var response = await http.PostAsync(o.ResolvedTokenUrl, content, ct);
        if (!response.IsSuccessStatusCode)
        {
            logger.LogWarning("DVSA token request failed with HTTP {Status}", (int)response.StatusCode);
            throw new VehicleDataException("Could not sign in to the DVSA MOT History API. Check the Dvsa settings.");
        }

        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
        var token = doc.RootElement.GetProperty("access_token").GetString()
                    ?? throw new VehicleDataException("DVSA returned an empty access token.");
        var seconds = doc.RootElement.TryGetProperty("expires_in", out var e) && e.TryGetInt32(out var s) ? s : 3600;

        cache.Set(TokenCacheKey, token, TimeSpan.FromSeconds(Math.Max(60, seconds - 300)));
        return token;
    }
}
