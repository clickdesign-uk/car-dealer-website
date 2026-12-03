namespace CarDealer.Core.Models;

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

/// <summary>"Demo" section: public demo site with a shared login and a nightly reset.</summary>
public class DemoOptions
{
    public bool Enabled { get; set; }

    /// <summary>Shown on the login page so visitors can try the admin.</summary>
    public string AdminEmail { get; set; } = "demo@example.com";
    public string AdminPassword { get; set; } = "try-the-demo-2026";

    /// <summary>Hour of the day (UK time) when all demo data is put back to the sample stock.</summary>
    public int ResetHour { get; set; } = 3;

    /// <summary>Most cars visitors can have in the demo at once (stops abuse).</summary>
    public int MaxCars { get; set; } = 40;

    /// <summary>Next reset time after <paramref name="nowUk"/> (both in UK local time).</summary>
    public static DateTime NextReset(DateTime nowUk, int hour)
    {
        var today = nowUk.Date.AddHours(Math.Clamp(hour, 0, 23));
        return nowUk < today ? today : today.AddDays(1);
    }
}

/// <summary>"Marketplace" section: many dealers and private sellers on one site.</summary>
/// <summary>
/// "Preview" section: a beta site before launch. Shows a banner, hides the site from search engines and
/// fills an empty site with clearly marked example cars. Turn it off at launch and the examples are removed.
/// </summary>
public class PreviewOptions
{
    public bool Enabled { get; set; }

    /// <summary>Banner text.</summary>
    public string Message { get; set; } = "Beta preview - the cars shown are examples and are not for sale. Launching soon.";
}

public class MarketplaceOptions
{
    public bool Enabled { get; set; }

    /// <summary>The town or area, used in page text, e.g. "Bolton".</summary>
    public string Area { get; set; } = "your area";

    /// <summary>Let members of the public sign up and list their car (adverts need approval).</summary>
    public bool PrivateSellers { get; set; } = true;

    /// <summary>Let dealers apply to list their stock (the owner approves each dealer).</summary>
    public bool DealerSignup { get; set; } = true;

    /// <summary>Commission % given to new dealers and private sellers (the owner can change it per seller).</summary>
    public decimal DealerCommissionPercent { get; set; }
    public decimal PrivateCommissionPercent { get; set; }

    /// <summary>Shown on the "Sell your car" page, e.g. "Free to list. 2% fee only when it sells."</summary>
    public string? PrivateFeeText { get; set; }
}
