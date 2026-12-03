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
                    scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>(),
                    o, logger, stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Demo reset failed; will try again at the next reset time");
            }
        }
    }

    /// <summary>Deletes all cars, photos and enquiries, then adds the sample stock again.</summary>
    public static async Task ResetAsync(AppDbContext db, PhotoStorage photos, UserManager<ApplicationUser> users, DemoOptions o, ILogger logger, CancellationToken ct = default)
    {
        await db.Enquiries.ExecuteDeleteAsync(ct);
        await db.CarPhotos.ExecuteDeleteAsync(ct);
        await db.Cars.ExecuteDeleteAsync(ct);
        // Visitors' test customer accounts go too.
        foreach (var customer in await db.CustomerUsers().ToListAsync(ct))
            await users.DeleteAsync(customer);

        var carsFolder = Path.GetDirectoryName(photos.CarFolder(0))!;
        if (Directory.Exists(carsFolder))
            Directory.Delete(carsFolder, recursive: true);

        SeedData.AddSampleCars(db, photos);
        await EnsureDemoAdminAsync(users, o);
        logger.LogInformation("Demo data reset to the sample stock");
    }

    /// <summary>Creates the shared demo login, or resets its password (and role) if a visitor changed it.</summary>
    public static async Task EnsureDemoAdminAsync(UserManager<ApplicationUser> users, DemoOptions o)
    {
        var email = o.AdminEmail.Trim().ToLowerInvariant();
        var user = await users.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true, FullName = "Demo admin" };
            await users.CreateAsync(user);
        }
        user.IsActive = true;
        user.LockoutEnd = null;
        user.PasswordHash = users.PasswordHasher.HashPassword(user, o.AdminPassword);
        await users.UpdateAsync(user);
        if (!await users.IsInRoleAsync(user, AppRoles.Admin))
            await users.AddToRoleAsync(user, AppRoles.Admin);
    }

    private static TimeZoneInfo FindUkTime()
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById("Europe/London"); }
        catch (TimeZoneNotFoundException) { return TimeZoneInfo.Utc; }
    }
}
