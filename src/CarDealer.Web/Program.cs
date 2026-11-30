using System.Threading.RateLimiting;
using CarDealer.Web.Data;
using CarDealer.Web.Models;
using CarDealer.Web.Services;
using CarDealer.Web.Services.VehicleData;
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
builder.Services.Configure<SiteOptions>(builder.Configuration.GetSection("Site"));
builder.Services.Configure<DvlaOptions>(builder.Configuration.GetSection("Dvla"));
builder.Services.Configure<DvsaOptions>(builder.Configuration.GetSection("Dvsa"));
builder.Services.Configure<SmtpOptions>(builder.Configuration.GetSection("Smtp"));
builder.Services.Configure<DemoOptions>(builder.Configuration.GetSection("Demo"));
builder.Services.Configure<MarketplaceOptions>(builder.Configuration.GetSection("Marketplace"));
builder.Services.Configure<PreviewOptions>(builder.Configuration.GetSection("Preview"));
builder.Services.AddHostedService<DemoReset>();
builder.Services.AddSingleton<PhotoStorage>();
builder.Services.AddSingleton<SiteUrl>();
builder.Services.AddSingleton<Branding>();
builder.Services.AddSingleton<EmailSender>();
builder.Services.AddSingleton<SellerLogos>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<CurrentUser>();
builder.Services.AddMemoryCache();

// ---- UK vehicle data (optional: only used when API keys are set) ----
builder.Services.AddHttpClient<DvlaClient>((sp, http) =>
{
    http.BaseAddress = new Uri(builder.Configuration["Dvla:BaseUrl"] ?? new DvlaOptions().BaseUrl);
    http.Timeout = TimeSpan.FromSeconds(10);
});
builder.Services.AddHttpClient<MotHistoryClient>((sp, http) =>
{
    http.BaseAddress = new Uri(builder.Configuration["Dvsa:BaseUrl"] ?? new DvsaOptions().BaseUrl);
    http.Timeout = TimeSpan.FromSeconds(10);
});
builder.Services.AddScoped<VehicleLookupService>();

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
        // Signs people out straight away if their login is removed or their password changes.
        o.Events.OnValidatePrincipal = AdminSession.ValidateAsync;
    });
builder.Services.AddAuthorization();

// At most 5 login attempts per minute from one IP address.
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy("login", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));

    // At most 5 enquiries per 10 minutes from one IP address (stops spam floods).
    o.AddPolicy("enquiry", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromMinutes(10), QueueLimit = 0 }));
});

// Behind Nginx: trust the X-Forwarded-* headers so the app knows the request was HTTPS
// and sees the visitor's real IP address.
builder.Services.Configure<ForwardedHeadersOptions>(o =>
    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto);

var app = builder.Build();

app.UseForwardedHeaders();

// Create/update database tables on start, create the first admin, add sample cars, tidy old enquiries.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
    AdminSeeder.EnsureFirstAdmin(db, app.Configuration, app.Logger);
    var demo = scope.ServiceProvider.GetRequiredService<Microsoft.Extensions.Options.IOptions<DemoOptions>>().Value;
    if (demo.Enabled)
        DemoReset.EnsureDemoAdmin(db, demo);
    var preview = app.Configuration.GetValue<bool>("Preview:Enabled");
    var photoStorage = scope.ServiceProvider.GetRequiredService<PhotoStorage>();
    if (demo.Enabled || preview || app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("SampleData:Enabled"))
    {
        SeedData.AddSampleCars(db, photoStorage);
        if (app.Configuration.GetValue<bool>("Marketplace:Enabled"))
            SeedData.AddSampleSellers(db);
    }
    else if (SeedData.RemoveSampleData(db, photoStorage) is int removed && removed > 0)
    {
        // Beta preview turned off: the site is live, so the example cars go.
        app.Logger.LogInformation("Removed {Count} example cars now the preview is over", removed);
    }

    // Privacy: don't keep buyers' messages for ever (default 12 months, set Enquiries:RetentionMonths).
    var months = app.Configuration.GetValue("Enquiries:RetentionMonths", 12);
    if (months > 0)
    {
        var removed = db.Enquiries.Where(e => e.CreatedAt < DateTime.UtcNow.AddMonths(-months)).ExecuteDelete();
        if (removed > 0)
            app.Logger.LogInformation("Deleted {Count} enquiries older than {Months} months", removed, months);
    }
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
