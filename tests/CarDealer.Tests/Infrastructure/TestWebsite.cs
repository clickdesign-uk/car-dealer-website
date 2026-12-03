using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CarDealer.Tests.Infrastructure;

/// <summary>
/// The whole website running in memory for the functional tests: a private SQLite database (created from the
/// model, with the sample cars), a temporary folder for photos, and a first administrator.
/// </summary>
public sealed partial class TestWebsite : WebApplicationFactory<Program>
{
    public const string AdminEmail = "admin@test.example";
    public string AdminPassword { get; } = "Admin-" + Guid.NewGuid().ToString("N")[..12];

    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly string _webRoot = Path.Combine(Path.GetTempPath(), "cardealer-tests-" + Guid.NewGuid().ToString("N"));

    public TestWebsite()
    {
        _connection.Open();
        Directory.CreateDirectory(_webRoot);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting(WebHostDefaults.WebRootKey, _webRoot);
        builder.UseSetting("ConnectionStrings:Default", "Server=not-used-by-the-tests");
        builder.UseSetting("Database:Migrate", "false");
        builder.UseSetting("SampleData:Enabled", "true");
        builder.UseSetting("Admin:Email", AdminEmail);
        builder.UseSetting("Admin:Password", AdminPassword);
        builder.UseSetting("Dealer:Name", "Test Dealer");
        builder.UseSetting("RateLimits:LoginPerMinute", "1000");
        builder.UseSetting("RateLimits:EnquiriesPer10Minutes", "1000");

        builder.ConfigureTestServices(services =>
        {
            // Swap MySQL for the in-memory SQLite database.
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll(typeof(IDbContextOptionsConfiguration<AppDbContext>));
            services.AddDbContext<AppDbContext>(o => o.UseSqlite(_connection));
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (!disposing)
            return;
        _connection.Dispose();
        try { Directory.Delete(_webRoot, recursive: true); } catch (IOException) { }
    }

    // ---------------------------------------------------------------- browser-like clients

    /// <summary>A visitor with their own cookies. Redirects aren't followed, so tests can check where they go.</summary>
    public HttpClient NewVisitor() =>
        CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = true });

    public async Task<HttpClient> SignedInAdminAsync()
    {
        var client = NewVisitor();
        var response = await SignInAsync(client, AdminEmail, AdminPassword);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        return client;
    }

    public async Task<HttpClient> SignedInAsync(string email, string password)
    {
        var client = NewVisitor();
        var response = await SignInAsync(client, email, password);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        return client;
    }

    public static async Task<HttpResponseMessage> SignInAsync(HttpClient client, string email, string password, string? returnUrl = null)
    {
        var page = "/Identity/Account/Login" + (returnUrl is null ? "" : "?ReturnUrl=" + Uri.EscapeDataString(returnUrl));
        return await PostFormAsync(client, page, page, new()
        {
            ["Input.Email"] = email,
            ["Input.Password"] = password,
            ["Input.RememberMe"] = "false",
        });
    }

    /// <summary>Opens <paramref name="formPage"/> for its anti-forgery token, then posts the fields to <paramref name="postTo"/>.</summary>
    public static async Task<HttpResponseMessage> PostFormAsync(HttpClient client, string formPage, string postTo, Dictionary<string, string> fields)
    {
        var token = await TokenAsync(client, formPage);
        var body = new Dictionary<string, string>(fields) { ["__RequestVerificationToken"] = token };
        return await client.PostAsync(postTo, new FormUrlEncodedContent(body));
    }

    /// <summary>Posts JSON the way admin.js / site.js do (token in the RequestVerificationToken header).</summary>
    public static async Task<HttpResponseMessage> PostJsonAsync(HttpClient client, string tokenPage, string postTo, object? body)
    {
        var token = await TokenAsync(client, tokenPage);
        var request = new HttpRequestMessage(HttpMethod.Post, postTo) { Content = body is null ? null : JsonContent(body) };
        request.Headers.Add("RequestVerificationToken", token);
        return await client.SendAsync(request);
    }

    public static async Task<string> TokenAsync(HttpClient client, string page)
    {
        var response = await client.GetAsync(page);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await response.Content.ReadAsStringAsync();
        var match = TokenField().Match(html);
        Assert.True(match.Success, $"No anti-forgery token on {page}");
        return WebUtility.HtmlDecode(match.Groups[1].Value);
    }

    /// <summary>Where a redirect goes: the path and query, whether the Location header is relative or absolute.</summary>
    public static string Where(HttpResponseMessage response)
    {
        var location = response.Headers.Location ?? throw new Xunit.Sdk.XunitException($"Expected a redirect but got {(int)response.StatusCode}");
        return location.IsAbsoluteUri ? location.PathAndQuery : location.OriginalString;
    }

    public static async Task<string> PageAsync(HttpClient client, string url)
    {
        var response = await client.GetAsync(url);
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"{url} returned {(int)response.StatusCode}");
        return await response.Content.ReadAsStringAsync();
    }

    private static StringContent JsonContent(object body) =>
        new(System.Text.Json.JsonSerializer.Serialize(body), System.Text.Encoding.UTF8, "application/json");

    [GeneratedRegex("name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"")]
    private static partial Regex TokenField();

    // ---------------------------------------------------------------- database helpers

    public async Task<T> WithDbAsync<T>(Func<AppDbContext, Task<T>> work)
    {
        using var scope = Services.CreateScope();
        return await work(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    public async Task<ApplicationUser> CreateUserAsync(string email, string password, string role, string fullName = "Test Person")
    {
        using var scope = Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true, FullName = fullName };
        var result = await users.CreateAsync(user, password);
        Assert.True(result.Succeeded, string.Join(" ", result.Errors.Select(e => e.Description)));
        await users.AddToRoleAsync(user, role);
        return user;
    }

    public async Task<bool> IsInRoleAsync(string email, string role)
    {
        using var scope = Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await users.FindByEmailAsync(email);
        return user is not null && await users.IsInRoleAsync(user, role);
    }

    /// <summary>A car that's on the website (one of the sample cars).</summary>
    public Task<Car> ListedCarAsync() =>
        WithDbAsync(db => db.Cars.AsNoTracking().Include(c => c.Photos).OrderBy(c => c.Id)
            .FirstAsync(c => c.Status == CarStatus.Available));

    public static string Unique(string name) => $"{name}-{Guid.NewGuid().ToString("N")[..8]}@test.example";
}
