using SkiaSharp;

namespace CarDealer.Web.Services;

/// <summary>
/// Turns an uploaded photo into a web-friendly JPEG: rotated the right way up,
/// at most <see cref="DefaultMaxSize"/> pixels on the longest side, and re-encoded.
/// Re-encoding drops all metadata (EXIF), including the GPS location phones add.
/// </summary>
public static class ImageProcessor
{
    public const int DefaultMaxSize = 1600;
    public const int DefaultQuality = 82;

    /// <summary>Returns the processed JPEG bytes, or null if the data isn't a readable image.</summary>
    public static byte[]? ToWebJpeg(byte[] input, int maxSize = DefaultMaxSize, int quality = DefaultQuality)
    {
        using var data = SKData.CreateCopy(input);
        using var codec = SKCodec.Create(data);
        if (codec is null)
            return null;

        var origin = codec.EncodedOrigin;
        var swap = origin is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop
                          or SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;

        // Size once rotated the right way up.
        var srcW = swap ? codec.Info.Height : codec.Info.Width;
        var srcH = swap ? codec.Info.Width : codec.Info.Height;
        if (srcW <= 0 || srcH <= 0)
            return null;

        var scale = Math.Min(1f, maxSize / (float)Math.Max(srcW, srcH));
        var outW = Math.Max(1, (int)Math.Round(srcW * scale));
        var outH = Math.Max(1, (int)Math.Round(srcH * scale));

        // JPEGs can be decoded straight at a smaller size, which saves a lot of memory for big phone photos.
        var decodeSize = codec.GetScaledDimensions(scale);
        var decodeInfo = new SKImageInfo(decodeSize.Width, decodeSize.Height, SKColorType.Rgba8888, SKAlphaType.Premul);
        using var bitmap = new SKBitmap(decodeInfo);
        var result = codec.GetPixels(decodeInfo, bitmap.GetPixels());
        if (result is not (SKCodecResult.Success or SKCodecResult.IncompleteInput))
            return null;

        var decW = swap ? bitmap.Height : bitmap.Width; // decoded size, rotated the right way up
        var decH = swap ? bitmap.Width : bitmap.Height;

        using var surface = SKSurface.Create(new SKImageInfo(outW, outH, SKColorType.Rgba8888, SKAlphaType.Premul));
        if (surface is null)
            return null;

        var canvas = surface.Canvas;
        canvas.Clear(SKColors.White); // transparent PNGs get a white background
        canvas.Scale(outW / (float)decW, outH / (float)decH);
        ApplyOrientation(canvas, origin, decW, decH);

        using var image = SKImage.FromBitmap(bitmap);
        canvas.DrawImage(image, 0, 0, new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));

        using var snapshot = surface.Snapshot();
        using var encoded = snapshot.Encode(SKEncodedImageFormat.Jpeg, quality);
        return encoded?.ToArray();
    }

    /// <summary>Sets up the canvas so drawing the stored image at (0,0) shows it the right way up in a w×h area.</summary>
    private static void ApplyOrientation(SKCanvas canvas, SKEncodedOrigin origin, float w, float h)
    {
        switch (origin)
        {
            case SKEncodedOrigin.TopRight:      // mirrored
                canvas.Translate(w, 0);
                canvas.Scale(-1, 1);
                break;
            case SKEncodedOrigin.BottomRight:   // upside down
                canvas.Translate(w, h);
                canvas.RotateDegrees(180);
                break;
            case SKEncodedOrigin.BottomLeft:    // mirrored vertically
                canvas.Translate(0, h);
                canvas.Scale(1, -1);
                break;
            case SKEncodedOrigin.LeftTop:       // transposed
                canvas.RotateDegrees(90);
                canvas.Scale(1, -1);
                break;
            case SKEncodedOrigin.RightTop:      // phone held upright: rotate 90° clockwise
                canvas.Translate(w, 0);
                canvas.RotateDegrees(90);
                break;
            case SKEncodedOrigin.RightBottom:   // transverse
                canvas.Translate(w, h);
                canvas.RotateDegrees(-90);
                canvas.Scale(1, -1);
                break;
            case SKEncodedOrigin.LeftBottom:    // rotate 90° anticlockwise
                canvas.Translate(0, h);
                canvas.RotateDegrees(-90);
                break;
        }
    }
}
