using ImageSearch.Api.Models;

namespace ImageSearch.Api.Services;

/// <summary>
/// Persists processed image variants to a per-job folder on local disk and
/// returns the URLs at which the static file middleware serves them. Layout:
/// <c>{RootPath}/{jobId}/{photoId}_small.jpg</c> and <c>..._thumb.jpg</c>.
/// </summary>
public sealed class ImageStore : IImageStore
{
    /// <summary>Request path the static file middleware maps to the storage root.</summary>
    public const string RequestPath = "/images";

    private readonly ImageStorageOptions _options;

    public ImageStore(ImageStorageOptions options)
    {
        _options = options;
    }

    public async Task<StoredImageUrls> SaveAsync(
        Guid jobId, string photoId, ResizedImages variants, CancellationToken cancellationToken)
    {
        var jobFolder = Path.Combine(_options.RootPath, jobId.ToString());
        Directory.CreateDirectory(jobFolder);

        var smallName = $"{photoId}_small.jpg";
        var thumbName = $"{photoId}_thumb.jpg";

        await File.WriteAllBytesAsync(
            Path.Combine(jobFolder, smallName), variants.Small, cancellationToken);
        await File.WriteAllBytesAsync(
            Path.Combine(jobFolder, thumbName), variants.Thumbnail, cancellationToken);

        return new StoredImageUrls(
            SmallUrl: $"{RequestPath}/{jobId}/{smallName}",
            ThumbnailUrl: $"{RequestPath}/{jobId}/{thumbName}");
    }
}
