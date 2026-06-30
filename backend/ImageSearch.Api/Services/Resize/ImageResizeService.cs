using ImageSearch.Api.Models;
using SkiaSharp;

namespace ImageSearch.Api.Services;

/// <summary>
/// Produces the two display variants for a downloaded image: a 1024px
/// longest-edge "small" and a 256px longest-edge "thumbnail", both as JPEG.
/// Aspect ratio is preserved via <see cref="ResizeCalculator"/>; SkiaSharp
/// performs the actual decode/scale/encode.
/// </summary>
public sealed class ImageResizeService : IImageResizeService
{
    private const int SmallLongestEdge = 1024;
    private const int ThumbnailLongestEdge = 256;
    private const int JpegQuality = 90;

    public ResizedImages Resize(byte[] original)
    {
        using var source = SKBitmap.Decode(original)
            ?? throw new InvalidOperationException("Image bytes could not be decoded.");

        var small = ScaleToLongestEdge(source, SmallLongestEdge);
        var thumbnail = ScaleToLongestEdge(source, ThumbnailLongestEdge);
        return new ResizedImages(small, thumbnail);
    }

    private static byte[] ScaleToLongestEdge(SKBitmap source, int longestEdge)
    {
        var (width, height) = ResizeCalculator.Fit(source.Width, source.Height, longestEdge);

        var info = new SKImageInfo(width, height);
        using var resized = source.Resize(info, SKSamplingOptions.Default)
            ?? throw new InvalidOperationException("Image could not be resized.");
        using var image = SKImage.FromBitmap(resized);
        using var data = image.Encode(SKEncodedImageFormat.Jpeg, JpegQuality);
        return data.ToArray();
    }
}
