using System.Text;
using CarDealer.Web.Services;
using Xunit;

namespace CarDealer.Tests;

public class PhotoStorageTests
{
    [Fact]
    public void Detects_jpeg() =>
        Assert.Equal(".jpg", PhotoStorage.DetectImageExtension(new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0, 0x10 }));

    [Fact]
    public void Detects_png() =>
        Assert.Equal(".png", PhotoStorage.DetectImageExtension(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0x0D }));

    [Fact]
    public void Detects_webp()
    {
        var header = Encoding.ASCII.GetBytes("RIFF").Concat(new byte[] { 1, 2, 3, 4 }).Concat(Encoding.ASCII.GetBytes("WEBP")).ToArray();
        Assert.Equal(".webp", PhotoStorage.DetectImageExtension(header));
    }

    [Theory]
    [InlineData("GIF89a......")]       // GIF not allowed
    [InlineData("<html><body>")]       // HTML renamed to .jpg
    [InlineData("%PDF-1.7....")]       // PDF
    [InlineData("RIFF....WAVE")]       // RIFF but not WebP (audio)
    [InlineData("")]
    public void Rejects_other_files(string start) =>
        Assert.Null(PhotoStorage.DetectImageExtension(Encoding.ASCII.GetBytes(start)));
}
