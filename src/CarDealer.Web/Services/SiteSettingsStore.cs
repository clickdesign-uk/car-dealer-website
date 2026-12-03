using CarDealer.Web.Data;
using CarDealer.Web.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CarDealer.Web.Services;

/// <summary>
/// The dealer details every page uses: the "Dealer" configuration section with anything saved on the
/// admin Settings page on top. Registered as <see cref="IOptions{DealerOptions}"/>, so existing code that
/// reads <c>IOptions&lt;DealerOptions&gt;</c> sees the admin's changes straight away.
/// </summary>
public class SiteSettingsStore(IOptionsMonitor<DealerOptions> config, IServiceScopeFactory scopes, ILogger<SiteSettingsStore> logger)
    : IOptions<DealerOptions>
{
    private readonly Lock _lock = new();
    private DealerOptions? _current;

    public DealerOptions Value
    {
        get
        {
            var current = _current;
            if (current is not null)
                return current;
            lock (_lock)
            {
                if (_current is not null)
                    return _current;
                if (!TryLoad(out var saved))
                    return config.CurrentValue.WithOverrides(null); // try the database again next time
                return _current = config.CurrentValue.WithOverrides(saved);
            }
        }
    }

    /// <summary>Call after saving the Settings page so the next request sees the new values.</summary>
    public void Refresh()
    {
        lock (_lock)
            _current = null;
    }

    private bool TryLoad(out SiteSettings? saved)
    {
        try
        {
            using var scope = scopes.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            saved = db.SiteSettings.AsNoTracking().OrderBy(s => s.Id).FirstOrDefault();
            return true;
        }
        catch (Exception ex)
        {
            // No database yet (e.g. tests, or before the first migration): use the configuration only.
            logger.LogDebug(ex, "Website settings could not be loaded; using configuration values.");
            saved = null;
            return false;
        }
    }
}
