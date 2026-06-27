namespace ImageSearch.Api.Services;

/// <summary>
/// Downloads a single original image as raw bytes. Extracted as an interface so
/// the orchestrator's fan-out and per-image error isolation can be tested with a
/// fake that returns bytes or throws for chosen images.
/// </summary>
public interface IImageDownloadService
{
    Task<byte[]> DownloadAsync(string url, CancellationToken cancellationToken);
}
