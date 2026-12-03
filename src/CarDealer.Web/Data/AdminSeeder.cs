using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CarDealer.Web.Data;

/// <summary>
/// Makes sure the Identity roles exist, and creates the first administrator from configuration
/// (Admin:Email and Admin:Password) when there's no administrator yet.
/// </summary>
public static class AdminSeeder
{
    public const int MinPasswordLength = AppRoles.MinStaffPasswordLength;

    public static async Task EnsureRolesAsync(RoleManager<IdentityRole<int>> roles)
    {
        foreach (var role in AppRoles.All)
        {
            if (!await roles.RoleExistsAsync(role))
                await roles.CreateAsync(new IdentityRole<int>(role));
        }
    }

    public static async Task EnsureFirstAdminAsync(AppDbContext db, UserManager<ApplicationUser> users, IConfiguration config, ILogger logger)
    {
        if (await db.AdminUsers().AnyAsync(u => u.SellerId == null))
            return;

        var email = config["Admin:Email"]?.Trim().ToLowerInvariant();
        var password = config["Admin:Password"];

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password))
        {
            logger.LogWarning("No admin user exists yet. Set Admin:Email and Admin:Password to create the first one.");
            return;
        }
        if (password.Length < MinPasswordLength)
        {
            logger.LogError("Admin:Password must be at least {Length} characters. No admin user was created.", MinPasswordLength);
            return;
        }

        var user = await users.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true, FullName = config["Admin:Name"] ?? "" };
            var created = await users.CreateAsync(user, password);
            if (!created.Succeeded)
            {
                logger.LogError("Could not create the first admin user: {Errors}", string.Join(" ", created.Errors.Select(e => e.Description)));
                return;
            }
        }
        await users.AddToRoleAsync(user, AppRoles.Admin);
        logger.LogInformation("Created the first admin user {Email}. You can now remove Admin:Password from the settings.", email);
    }
}
