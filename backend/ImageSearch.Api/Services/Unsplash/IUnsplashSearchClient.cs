using ImageSearch.Api.Models;

namespace ImageSearch.Api.Services;

/// <summary>
/// Fetches photos matching a query from Unsplash. Extracted as an interface so
/// the orchestrator can be exercised with a fake that returns canned results
/// (or throws) without hitting the live API or burning rate limit.
/// </summary>
public interface IUnsplashSearchClient
{
    Task<IReadOnlyList<UnsplashPhoto>> SearchAsync(string query, CancellationToken cancellationToken);
}
