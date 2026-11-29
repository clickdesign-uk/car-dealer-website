using System.Globalization;

namespace CarDealer.Web.Services;

/// <summary>Saves and deletes car photos under wwwroot/uploads/cars/{carId}/.</summary>
public class PhotoStorage(IWebHostEnvironment env)
{
    public const long MaxFileBytes = 10 * 1024 * 1024;   // 10 MB per photo
    public const int MaxPhotosPerCar = 30;
    public const long MaxUploadBytes = 50 * 1024 * 1024; // per upload request (matches the server's Nginx limit)

    public string CarFolder(int carId) =>
        Path.Combine(env.WebRootPath, "uploads", "cars", carId.ToString(CultureInfo.InvariantCulture));

    /// <summary>
    /// Works out the image type from the file's first bytes (not its name), so renamed
    /// non-image files are rejected. Returns ".jpg", ".png", ".webp" or null.
    /// </summary>
    public static string? DetectImageExtension(ReadOnlySpan<byte> header)
    {
        if (header.Length >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF)
            return ".jpg";
        if (header.Length >= 8 && header[..8].SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }))
            return ".png";
        if (header.Length >= 12 && header[..4].SequenceEqual("RIFF"u8) && header[8..12].SequenceEqual("WEBP"u8))
            return ".webp";
        return null;
    }

    /// <summary>
    /// Saves one uploaded photo and returns its new file name. The photo is rotated the right way up,
    /// resized for the web and saved as JPEG without metadata (no GPS location).
    /// </summary>
    /// <exception cref="PhotoRejectedException">The file is empty, too big or not a supported image.</exception>
    public async Task<string> SaveAsync(int carId, IFormFile file, CancellationToken ct = default)
    {
        var shownName = Path.GetFileName(file.FileName);
        if (file.Length == 0)
            throw new PhotoRejectedException(shownName + " is empty.");
        if (file.Length > MaxFileBytes)
            throw new PhotoRejectedException(shownName + " is larger than 10 MB.");

        byte[] original;
        await using (var input = file.OpenReadStream())
        using (var buffer = new MemoryStream((int)file.Length))
        {
            await input.CopyToAsync(buffer, ct);
            original = buffer.ToArray();
        }

        if (DetectImageExtension(original) is null)
            throw new PhotoRejectedException(shownName + " is not a JPEG, PNG or WebP image.");

        var processed = await Task.Run(() => ImageProcessor.ToWebJpeg(original), ct)
            ?? throw new PhotoRejectedException(shownName + " could not be read as an image.");

        var folder = CarFolder(carId);
        Directory.CreateDirectory(folder);
        var fileName = Guid.NewGuid().ToString("N") + ".jpg";
        await File.WriteAllBytesAsync(Path.Combine(folder, fileName), processed, ct);
        return fileName;
    }

    public void Delete(int carId, string fileName)
    {
        if (fileName.Length == 0 || fileName != Path.GetFileName(fileName))
            return; // never touch anything outside the car's folder
        var path = Path.Combine(CarFolder(carId), fileName);
        if (File.Exists(path))
            File.Delete(path);
    }

    public void DeleteAll(int carId)
    {
        var folder = CarFolder(carId);
        if (Directory.Exists(folder))
            Directory.Delete(folder, recursive: true);
    }
}

public class PhotoRejectedException(string message) : Exception(message);
