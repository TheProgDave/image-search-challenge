using ImageSearch.Api.Services;
using SkiaSharp;

namespace ImageSearch.Tests;

public class ImageResizeServiceTests
{
    [Fact]
    public void Resize_Landscape_ProducesSmall1024AndThumb256PreservingAspectRatio()
    {
        var original = CreateImageBytes(2000, 1000);
        var service = new ImageResizeService();

        var result = service.Resize(original);

        AssertDimensions(result.Small, 1024, 512);
        AssertDimensions(result.Thumbnail, 256, 128);
    }

    [Fact]
    public void Resize_Portrait_PreservesOrientationAtBothTargets()
    {
        var original = CreateImageBytes(1000, 2000);
        var service = new ImageResizeService();

        var result = service.Resize(original);

        AssertDimensions(result.Small, 512, 1024);
        AssertDimensions(result.Thumbnail, 128, 256);
    }

    private static void AssertDimensions(byte[] imageBytes, int expectedWidth, int expectedHeight)
    {
        using var bitmap = SKBitmap.Decode(imageBytes);
        Assert.NotNull(bitmap);
        Assert.Equal(expectedWidth, bitmap.Width);
        Assert.Equal(expectedHeight, bitmap.Height);
    }

    private static byte[] CreateImageBytes(int width, int height)
    {
        using var bitmap = new SKBitmap(width, height);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.CornflowerBlue);
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Jpeg, 90);
        return data.ToArray();
    }
}
