namespace ImageSearch.Api.Services;

/// <summary>
/// Pure dimension math for longest-edge resizing. Given a source size and a
/// target for the longest edge, returns the scaled size that preserves the
/// aspect ratio. Kept separate from <see cref="ImageResizeService"/> so the
/// arithmetic is verifiable without decoding real images.
/// </summary>
public static class ResizeCalculator
{
    public static (int Width, int Height) Fit(int width, int height, int longestEdge)
    {
        var scale = (double)longestEdge / Math.Max(width, height);
        var scaledWidth = (int)Math.Round(width * scale);
        var scaledHeight = (int)Math.Round(height * scale);
        return (scaledWidth, scaledHeight);
    }
}
