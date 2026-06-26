using ImageSearch.Api.Models;

namespace ImageSearch.Api.Services;

/// <summary>
/// Coordinates a single search: fetches results via <see cref="UnsplashSearchClient"/>,
/// selects the top images by like count, and maps them to the response shape the
/// front end renders. Download/resize land in a later slice — for now the response
/// carries Unsplash's own image URLs directly.
/// </summary>
public sealed class ImageSearchOrchestrator : IImageSearchService
{
    private readonly UnsplashSearchClient _client;

    public ImageSearchOrchestrator(UnsplashSearchClient client)
    {
        _client = client;
    }

    public async Task<SearchResponse> SearchAsync(string query, CancellationToken cancellationToken)
    {
        var photos = await _client.SearchAsync(query, cancellationToken);
        var selected = ImageSelector.SelectTop(photos);

        var images = selected
            .Select(p => new ImageResult(
                Id: p.Id,
                ThumbnailUrl: p.ThumbnailUrl,
                SmallUrl: p.SmallUrl,
                AuthorName: p.AuthorName,
                AuthorProfileUrl: p.AuthorProfileUrl,
                Likes: p.Likes))
            .ToList();

        var message = images.Count == 0
            ? $"No images found for \"{query}\"."
            : $"Showing {images.Count} result(s) for \"{query}\".";

        return new SearchResponse(Success: true, Message: message, Images: images);
    }
}
