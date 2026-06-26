using ImageSearch.Api.Models;

namespace ImageSearch.Api.Services;

/// <summary>
/// Runs a search query through the back-end pipeline and returns the images to
/// display. The mock implementation returns placeholder data; later slices
/// replace it with the real Unsplash search, download, and resize pipeline.
/// </summary>
public interface IImageSearchService
{
    Task<SearchResponse> SearchAsync(string query, CancellationToken cancellationToken);
}
