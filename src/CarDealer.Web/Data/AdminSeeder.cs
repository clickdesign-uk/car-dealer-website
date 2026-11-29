using CarDealer.Web.Models;
using Microsoft.AspNetCore.Identity;

namespace CarDealer.Web.Data;

/// <summary>
/// Creates the first admin login from configuration (Admin:Email and Admin:Password)
/// when the database has no admin users yet. Does nothing once an admin exists.
/// </summary>
public static class AdminSeeder
{
    public const int MinPasswordLength = 12;

    public static void EnsureFirstAdmin(AppDbContext db, IConfiguration config, ILogger logger)
    {
        if (db.AdminUsers.Any())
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

        var user = new AdminUser { Email = email };
        user.PasswordHash = new PasswordHasher<AdminUser>().HashPassword(user, password);
        db.AdminUsers.Add(user);
        db.SaveChanges();

        logger.LogInformation("Created the first admin user {Email}. You can now remove Admin:Password from the settings.", email);
    }
}
