using System.Globalization;
using System.Text.RegularExpressions;
using CarDealer.Web.Models;
using Microsoft.Extensions.Options;

namespace CarDealer.Web.Services;

/// <summary>The dealer's logo (uploaded in the admin) and brand colour (from settings).</summary>
public partial class Branding(IWebHostEnvironment env, IOptions<DealerOptions> dealer)
{
    public const long MaxLogoBytes = 2 * 1024 * 1024;
    private static readonly string[] LogoExtensions = [".png", ".jpg", ".webp"];

    private string SiteFolder => Path.Combine(env.WebRootPath, "uploads", "site");

    /// <summary>Logo to show in the header, or null to show the dealer name.</summary>
    public string? LogoUrl
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(dealer.Value.LogoUrl))
                return dealer.Value.LogoUrl;
            var file = FindLogoFile();
            if (file is null)
                return null;
            var version = File.GetLastWriteTimeUtc(file).Ticks.ToString(CultureInfo.InvariantCulture);
            return "/uploads/site/" + Path.GetFileName(file) + "?v=" + version;
        }
    }

    public bool HasUploadedLogo => FindLogoFile() is not null;

    public async Task SaveLogoAsync(IFormFile file, CancellationToken ct = default)
    {
        if (file.Length == 0 || file.Length > MaxLogoBytes)
            throw new PhotoRejectedException("The logo must be an image under 2 MB.");

        byte[] bytes;
        using (var buffer = new MemoryStream())
        {
            await file.CopyToAsync(buffer, ct);
            bytes = buffer.ToArray();
        }
        var extension = PhotoStorage.DetectImageExtension(bytes)
            ?? throw new PhotoRejectedException("The logo must be a PNG, JPEG or WebP image (PNG with a transparent background works best).");

        DeleteLogo();
        Directory.CreateDirectory(SiteFolder);
        await File.WriteAllBytesAsync(Path.Combine(SiteFolder, "logo" + extension), bytes, ct);
    }

    public void DeleteLogo()
    {
        foreach (var ext in LogoExtensions)
        {
            var path = Path.Combine(SiteFolder, "logo" + ext);
            if (File.Exists(path))
                File.Delete(path);
        }
    }

    // ---------------------------------------------------------------- banner and About photos

    public const long MaxImageBytes = PhotoStorage.MaxFileBytes;

    private string? FindImage(SiteImage image) =>
        LogoExtensions.Select(ext => Path.Combine(SiteFolder, image.ToString().ToLowerInvariant() + ext)).FirstOrDefault(File.Exists);

    public bool HasUploaded(SiteImage image) => FindImage(image) is not null;

    /// <summary>The uploaded photo, or null to use the built-in look.</summary>
    public string? ImageUrl(SiteImage image) =>
        FindImage(image) is string file
            ? "/uploads/site/" + Path.GetFileName(file) + "?v=" + File.GetLastWriteTimeUtc(file).Ticks.ToString(CultureInfo.InvariantCulture)
            : null;

    public async Task SaveImageAsync(SiteImage image, IFormFile file, CancellationToken ct = default)
    {
        if (file.Length == 0 || file.Length > MaxImageBytes)
            throw new PhotoRejectedException("The photo must be an image under 10 MB.");
        using var buffer = new MemoryStream();
        await file.CopyToAsync(buffer, ct);
        var bytes = buffer.ToArray();
        var extension = PhotoStorage.DetectImageExtension(bytes)
            ?? throw new PhotoRejectedException("The photo must be a JPEG, PNG or WebP image.");
        DeleteImage(image);
        Directory.CreateDirectory(SiteFolder);
        await File.WriteAllBytesAsync(Path.Combine(SiteFolder, image.ToString().ToLowerInvariant() + extension), bytes, ct);
    }

    public void DeleteImage(SiteImage image)
    {
        while (FindImage(image) is string file)
            File.Delete(file);
    }

    private string? FindLogoFile() =>
        LogoExtensions.Select(ext => Path.Combine(SiteFolder, "logo" + ext)).FirstOrDefault(File.Exists);

    /// <summary>CSS that swaps the default red for the dealer's colour, or null to keep the default.</summary>
    public string? ThemeCss => ThemeCssFor(dealer.Value.PrimaryColour);

    /// <summary>Only plain hex colours are accepted, so nothing else can end up in the page's CSS.</summary>
    public static string? ThemeCssFor(string? hex)
    {
        if (string.IsNullOrWhiteSpace(hex) || !HexColour().IsMatch(hex.Trim()))
            return null;
        var h = hex.Trim().TrimStart('#');
        if (h.Length == 3)
            h = string.Concat(h.Select(c => $"{c}{c}"));

        var r = Convert.ToInt32(h[..2], 16);
        var g = Convert.ToInt32(h[2..4], 16);
        var b = Convert.ToInt32(h[4..6], 16);

        static string Hex(double r, double g, double b) =>
            $"#{(int)Math.Round(r):x2}{(int)Math.Round(g):x2}{(int)Math.Round(b):x2}";

        var main = Hex(r, g, b);
        var darker = Hex(r * .85, g * .85, b * .85);
        var lightest = Hex(r + (255 - r) * .92, g + (255 - g) * .92, b + (255 - b) * .92);

        return ":root{" +
               $"--sm-primary:{main};--sm-primary-600:{darker};--sm-primary-50:{lightest};" +
               $"--bs-primary:{main};--bs-primary-rgb:{r},{g},{b};--bs-link-color:{main};--bs-link-color-rgb:{r},{g},{b};--bs-link-hover-color:{darker};" +
               "}" +
               $".btn-primary{{box-shadow:0 6px 18px -8px rgba({r},{g},{b},.7)}}" +
               $".brand-mark{{background:linear-gradient(135deg,{main},{darker});box-shadow:0 6px 16px -6px rgba({r},{g},{b},.8)}}" +
               $".admin-nav a.active{{background:{main};box-shadow:0 8px 20px -10px rgba({r},{g},{b},.9)}}" +
               $".cta-band{{background:linear-gradient(120deg,{darker} 0%,{main} 100%)}}" +
               $".form-control:focus,.form-select:focus{{border-color:rgba({r},{g},{b},.55);box-shadow:0 0 0 .2rem rgba({r},{g},{b},.12)}}";
    }

    private static readonly Regex HexColourPattern = new("^#?([0-9a-fA-F]{3}|[0-9a-fA-F]{6})$", RegexOptions.Compiled);
    private static Regex HexColour() => HexColourPattern;
}

/// <summary>Photos of the website itself (not of cars), uploaded in the admin.</summary>
public enum SiteImage { Banner, About }
