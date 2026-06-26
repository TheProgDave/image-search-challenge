using ImageSearch.Api.Models;

namespace ImageSearch.Api.Services;

/// <summary>
/// Coordinates a single search: fetches results via <see cref="UnsplashSearchClient"/>,
/// selects the top images by like count, then downloads, resizes, and stores each
/// one, returning URLs to the served thumbnail/small variants. Processing is
/// sequential for this slice — concurrency control lands in issue 004.
/// </summary>
public sealed class ImageSearchOrchestrator : IImageSearchService
{
    private readonly UnsplashSearchClient _client;
    private readonly ImageDownloadService _downloader;
    private readonly ImageResizeService _resizer;
    private readonly ImageStore _store;

    public ImageSearchOrchestrator(
        UnsplashSearchClient client,
        ImageDownloadService downloader,
        ImageResizeService resizer,
        ImageStore store)
    {
        _client = client;
        _downloader = downloader;
        _resizer = resizer;
        _store = store;
    }

    public async Task<SearchResponse> SearchAsync(string query, CancellationToken cancellationToken)
    {
        var photos = await _client.SearchAsync(query, cancellationToken);
        var selected = ImageSelector.SelectTop(photos);

        var jobId = Guid.NewGuid();
        var images = new List<ImageResult>(selected.Count);

        foreach (var photo in selected)
        {
            var original = await _downloader.DownloadAsync(photo.SourceUrl, cancellationToken);
            var variants = _resizer.Resize(original);
            var urls = await _store.SaveAsync(jobId, photo.Id, variants, cancellationToken);

            images.Add(new ImageResult(
                Id: photo.Id,
                ThumbnailUrl: urls.ThumbnailUrl,
                SmallUrl: urls.SmallUrl,
                AuthorName: photo.AuthorName,
                AuthorProfileUrl: photo.AuthorProfileUrl,
                Likes: photo.Likes));
        }

        var message = images.Count == 0
            ? $"No images found for \"{query}\"."
            : $"Showing {images.Count} result(s) for \"{query}\".";

        return new SearchResponse(Success: true, Message: message, Images: images);
    }
}
