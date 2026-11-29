namespace CarDealer.Web.Models;

/// <summary>"Site" section: public address of the website.</summary>
public class SiteOptions
{
    /// <summary>e.g. https://usedcarsinbolton.com. If empty, the address of the current request is used.</summary>
    public string? BaseUrl { get; set; }
}

/// <summary>"Dvla" section: DVLA Vehicle Enquiry Service (number plate lookup).</summary>
public class DvlaOptions
{
    public string? ApiKey { get; set; }
    public string BaseUrl { get; set; } = "https://driver-vehicle-licensing.api.gov.uk/vehicle-enquiry/v1/";

    public bool IsConfigured => !string.IsNullOrWhiteSpace(ApiKey);
}

/// <summary>"Dvsa" section: DVSA MOT History API.</summary>
public class DvsaOptions
{
    public string? ClientId { get; set; }
    public string? ClientSecret { get; set; }
    public string? ApiKey { get; set; }

    /// <summary>The tenant ID from the token URL DVSA emails you.</summary>
    public string? TenantId { get; set; }

    /// <summary>Optional: the full token URL from DVSA (overrides TenantId).</summary>
    public string? TokenUrl { get; set; }

    public string Scope { get; set; } = "https://tapi.dvsa.gov.uk/.default";
    public string BaseUrl { get; set; } = "https://history.mot.api.gov.uk/v1/trade/vehicles/";

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(ClientId) && !string.IsNullOrWhiteSpace(ClientSecret) &&
        !string.IsNullOrWhiteSpace(ApiKey) &&
        (!string.IsNullOrWhiteSpace(TokenUrl) || !string.IsNullOrWhiteSpace(TenantId));

    public string ResolvedTokenUrl => !string.IsNullOrWhiteSpace(TokenUrl)
        ? TokenUrl!
        : $"https://login.microsoftonline.com/{TenantId}/oauth2/v2.0/token";
}

/// <summary>"Smtp" section: sending enquiry emails.</summary>
public class SmtpOptions
{
    public string? Host { get; set; }
    public int Port { get; set; } = 587;
    public string? Username { get; set; }
    public string? Password { get; set; }

    /// <summary>Sender address, e.g. "Used Cars in Bolton &lt;noreply@usedcarsinbolton.com&gt;".</summary>
    public string? From { get; set; }

    public bool UseStartTls { get; set; } = true;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(Host) && !string.IsNullOrWhiteSpace(From);
}
