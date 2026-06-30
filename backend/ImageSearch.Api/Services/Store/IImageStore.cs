using ImageSearch.Api.Models;

namespace ImageSearch.Api.Services;

/// <summary>
/// Persists an image's variants and returns their served URLs. Extracted as an
/// interface so the orchestrator can be tested with a fake store that records
/// calls without touching the disk.
/// </summary>
public interface IImageStore
{
    Task<StoredImageUrls> SaveAsync(
        Guid jobId, string photoId, ResizedImages variants, CancellationToken cancellationToken);
}
