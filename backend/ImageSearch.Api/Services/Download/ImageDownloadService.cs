namespace ImageSearch.Api.Services;

/// <summary>
/// Downloads a single original image from a URL as raw bytes, ready to hand to
/// <see cref="ImageResizeService"/>. Throws on a non-success status so callers
/// can isolate per-image failures.
/// </summary>
public sealed class ImageDownloadService : IImageDownloadService
{
    private readonly HttpClient _http;

    public ImageDownloadService(HttpClient http)
    {
        _http = http;
    }

    public async Task<byte[]> DownloadAsync(string url, CancellationToken cancellationToken)
    {
        using var response = await _http.GetAsync(url, cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsByteArrayAsync(cancellationToken);
    }
}
