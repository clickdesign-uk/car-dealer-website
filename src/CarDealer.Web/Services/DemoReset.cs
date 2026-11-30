using CarDealer.Web.Data;
using CarDealer.Web.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CarDealer.Web.Services;

/// <summary>
/// Demo site only (Demo:Enabled = true): keeps the shared demo login working and puts all cars,
/// photos and enquiries back to the sample stock every night.
/// </summary>
public class DemoReset(IServiceScopeFactory scopes, IOptions<DemoOptions> options, ILogger<DemoReset> logger) : BackgroundService
{
    private static readonly TimeZoneInfo UkTime = FindUkTime();

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var o = options.Value;
        if (!o.Enabled)
            return;

        while (!stoppingToken.IsCancellationRequested)
        {
            var nowUk = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, UkTime);
            var next = DemoOptions.NextReset(nowUk, o.ResetHour);
            logger.LogInformation("Next demo reset at {Next:yyyy-MM-dd HH:mm} UK time", next);

            try { await Task.Delay(next - nowUk, stoppingToken); }
            catch (TaskCanceledException) { return; }

            try
            {
                using var scope = scopes.CreateScope();
                await ResetAsync(
                    scope.ServiceProvider.GetRequiredService<AppDbContext>(),
                    scope.ServiceProvider.GetRequiredService<PhotoStorage>(),
                    o, logger, stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Demo reset failed; will try again at the next reset time");
            }
        }
    }

    /// <summary>Deletes all cars, photos and enquiries, then adds the sample stock again.</summary>
    public static async Task ResetAsync(AppDbContext db, PhotoStorage photos, DemoOptions o, ILogger logger, CancellationToken ct = default)
    {
        await db.Enquiries.ExecuteDeleteAsync(ct);
        await db.CarPhotos.ExecuteDeleteAsync(ct);
        await db.Cars.ExecuteDeleteAsync(ct);

        var carsFolder = Path.GetDirectoryName(photos.CarFolder(0))!;
        if (Directory.Exists(carsFolder))
            Directory.Delete(carsFolder, recursive: true);

        SeedData.AddSampleCars(db, photos);
        EnsureDemoAdmin(db, o);
        logger.LogInformation("Demo data reset to the sample stock");
    }

    /// <summary>Creates the shared demo login, or resets its password if a visitor changed it.</summary>
    public static void EnsureDemoAdmin(AppDbContext db, DemoOptions o)
    {
        var email = o.AdminEmail.Trim().ToLowerInvariant();
        var user = db.AdminUsers.FirstOrDefault(u => u.Email == email);
        if (user is null)
        {
            user = new AdminUser { Email = email };
            db.AdminUsers.Add(user);
        }
        user.PasswordHash = new PasswordHasher<AdminUser>().HashPassword(user, o.AdminPassword);
        db.SaveChanges();
    }

    private static TimeZoneInfo FindUkTime()
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById("Europe/London"); }
        catch (TimeZoneNotFoundException) { return TimeZoneInfo.Utc; }
    }
}
