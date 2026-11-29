using System.Threading.RateLimiting;
using CarDealer.Web.Data;
using CarDealer.Web.Models;
using CarDealer.Web.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// ---- Database (MySQL) ----
var connectionString = builder.Configuration.GetConnectionString("Default");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "ConnectionStrings:Default is not set. Locally: dotnet user-secrets set \"ConnectionStrings:Default\" \"...\". " +
        "On a server: set the ConnectionStrings__Default environment variable.");
}

// Fixed version so startup and "dotnet ef" don't need to connect to detect it.
var serverVersion = ServerVersion.Parse(builder.Configuration["Database:ServerVersion"] ?? "8.0.36-mysql");
builder.Services.AddDbContext<AppDbContext>(o => o.UseMySql(connectionString, serverVersion));

// ---- App services ----
builder.Services.AddControllersWithViews(o =>
    // Every form POST must carry the anti-forgery token (tag helper forms add it automatically).
    o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));
builder.Services.Configure<DealerOptions>(builder.Configuration.GetSection("Dealer"));
builder.Services.AddSingleton<PhotoStorage>();

// ---- Admin login (cookie) ----
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.LoginPath = "/admin/login";
        o.LogoutPath = "/admin/logout";
        o.AccessDeniedPath = "/admin/login";
        o.Cookie.Name = "cardealer.admin";
        o.Cookie.HttpOnly = true;
        o.Cookie.SameSite = SameSiteMode.Lax;
        o.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest; // HTTPS-only on the live site
        o.ExpireTimeSpan = TimeSpan.FromDays(14);
        o.SlidingExpiration = true;
    });
builder.Services.AddAuthorization();

// At most 5 login attempts per minute from one IP address.
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy("login", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
});

// Behind Nginx: trust the X-Forwarded-* headers so the app knows the request was HTTPS
// and sees the visitor's real IP address.
builder.Services.Configure<ForwardedHeadersOptions>(o =>
    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto);

var app = builder.Build();

app.UseForwardedHeaders();

// Create/update database tables on start, create the first admin, and add sample cars when developing.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
    AdminSeeder.EnsureFirstAdmin(db, app.Configuration, app.Logger);
    if (app.Environment.IsDevelopment())
        SeedData.AddSampleCars(db);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();   // serves uploaded car photos from wwwroot/uploads
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();
app.MapControllerRoute(
        name: "default",
        pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
