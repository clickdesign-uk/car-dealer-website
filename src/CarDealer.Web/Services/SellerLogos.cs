namespace CarDealer.Web.Services;

/// <summary>Saves dealer logos in wwwroot/uploads/sellers/.</summary>
public class SellerLogos(IWebHostEnvironment env)
{
    public const long MaxBytes = 2 * 1024 * 1024;

    private string Folder => Path.Combine(env.WebRootPath, "uploads", "sellers");

    /// <summary>Saves the logo and returns its file name. Deletes <paramref name="oldFileName"/> if given.</summary>
    public async Task<string> SaveAsync(int sellerId, IFormFile file, string? oldFileName, CancellationToken ct = default)
    {
        if (file.Length == 0 || file.Length > MaxBytes)
            throw new PhotoRejectedException("The logo must be an image under 2 MB.");

        using var buffer = new MemoryStream();
        await file.CopyToAsync(buffer, ct);
        var bytes = buffer.ToArray();
        var extension = PhotoStorage.DetectImageExtension(bytes)
            ?? throw new PhotoRejectedException("The logo must be a PNG, JPEG or WebP image.");

        Directory.CreateDirectory(Folder);
        var fileName = $"{sellerId}-{Guid.NewGuid():N}{extension}";
        await File.WriteAllBytesAsync(Path.Combine(Folder, fileName), bytes, ct);
        Delete(oldFileName);
        return fileName;
    }

    public void Delete(string? fileName)
    {
        if (string.IsNullOrEmpty(fileName) || fileName != Path.GetFileName(fileName))
            return;
        var path = Path.Combine(Folder, fileName);
        if (File.Exists(path))
            File.Delete(path);
    }
}
