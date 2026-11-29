using CarDealer.Web.Models;
using Microsoft.Extensions.Options;

namespace CarDealer.Web.Services;

/// <summary>Builds absolute links (for sitemaps, emails and social sharing).</summary>
public class SiteUrl(IOptions<SiteOptions> options)
{
    /// <summary>e.g. "https://usedcarsinbolton.com" (no trailing slash).</summary>
    public string Base(HttpRequest request)
    {
        var configured = options.Value.BaseUrl;
        if (!string.IsNullOrWhiteSpace(configured))
            return configured.TrimEnd('/');
        return $"{request.Scheme}://{request.Host}";
    }

    public string Absolute(HttpRequest request, string path) =>
        Base(request) + (path.StartsWith('/') ? path : "/" + path);
}
