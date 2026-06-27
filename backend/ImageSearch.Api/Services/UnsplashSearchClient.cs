using System.Text.Json;
using ImageSearch.Api.Models;
using ImageSearch.Api.Models.Unsplash;

namespace ImageSearch.Api.Services;

/// <summary>
/// Calls the Unsplash photo search endpoint and parses the response into
/// <see cref="UnsplashPhoto"/> records. Keeps Unsplash's JSON shape and auth
/// details contained behind a typed interface.
/// </summary>
public sealed class UnsplashSearchClient : IUnsplashSearchClient
{
    // Unsplash caps results per page; the challenge only uses the first page.
    private const int ResultsPerPage = 25;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    private readonly HttpClient _http;
    private readonly UnsplashOptions _options;
    private readonly IRateLimitTracker _rateLimitTracker;

    public UnsplashSearchClient(HttpClient http, UnsplashOptions options, IRateLimitTracker rateLimitTracker)
    {
        _http = http;
        _options = options;
        _rateLimitTracker = rateLimitTracker;
    }

    public async Task<IReadOnlyList<UnsplashPhoto>> SearchAsync(
        string query, CancellationToken cancellationToken)
    {
        var requestUri =
            $"{_options.BaseUrl}/search/photos" +
            $"?query={Uri.EscapeDataString(query)}&per_page={ResultsPerPage}";

        using var request = new HttpRequestMessage(HttpMethod.Get, requestUri);
        // Unsplash authenticates public requests with a "Client-ID" prefix.
        request.Headers.Add("Authorization", $"Client-ID {_options.AccessKey}");

        using var response = await _http.SendAsync(request, cancellationToken);

        // Read before EnsureSuccessStatusCode so a 429 still updates the tracker to 0.
        if (response.Headers.TryGetValues("X-Ratelimit-Remaining", out var values) &&
            int.TryParse(values.First(), out var remaining))
        {
            _rateLimitTracker.Update(remaining);
        }

        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        var payload = await JsonSerializer.DeserializeAsync<SearchResponseDto>(
            stream, JsonOptions, cancellationToken);

        if (payload?.Results is null)
        {
            return [];
        }

        return payload.Results
            .Select(r => new UnsplashPhoto(
                Id: r.Id,
                Likes: r.Likes,
                AuthorName: r.User?.Name ?? string.Empty,
                AuthorProfileUrl: r.User?.Links?.Html ?? string.Empty,
                ThumbnailUrl: r.Urls?.Thumb ?? string.Empty,
                SmallUrl: r.Urls?.Small ?? string.Empty,
                // Full-resolution original we download and resize down from.
                SourceUrl: r.Urls?.Full ?? string.Empty))
            .ToList();
    }
}
