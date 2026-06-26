using ImageSearch.Api.Models;

namespace ImageSearch.Api.Services;

/// <summary>
/// Placeholder search service for the end-to-end skeleton. Returns ten stable
/// mock images so the full request/response/render path can be exercised
/// before the real Unsplash pipeline is wired up.
/// </summary>
public sealed class MockImageSearchService : IImageSearchService
{
    private const int MockImageCount = 10;

    public Task<SearchResponse> SearchAsync(string query, CancellationToken cancellationToken)
    {
        var images = Enumerable.Range(1, MockImageCount)
            .Select(i =>
            {
                // picsum.photos serves real placeholder images at the requested
                // dimensions, so the grid renders something visible.
                var seed = $"{query}-{i}";
                return new ImageResult(
                    Id: seed,
                    ThumbnailUrl: $"https://picsum.photos/seed/{Uri.EscapeDataString(seed)}/256",
                    SmallUrl: $"https://picsum.photos/seed/{Uri.EscapeDataString(seed)}/1024",
                    AuthorName: $"Sample Author {i}",
                    AuthorProfileUrl: "https://unsplash.com",
                    Likes: (MockImageCount - i + 1) * 10);
            })
            .ToList();

        var response = new SearchResponse(
            Success: true,
            Message: $"Returned {images.Count} mock images for \"{query}\".",
            Images: images);

        return Task.FromResult(response);
    }
}
