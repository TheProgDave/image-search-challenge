using System.Net;
using ImageSearch.Api.Services;

namespace ImageSearch.Tests;

public class UnsplashSearchClientTests
{
    // ── rate-limit header tracking ────────────────────────────────────────────

    [Fact]
    public async Task SearchAsync_UpdatesTrackerWithRateLimitRemainingHeader()
    {
        var tracker = new CapturingTracker();
        var headers = new Dictionary<string, string> { ["X-Ratelimit-Remaining"] = "42" };
        var client = CreateClient("""{ "results": [] }""", out _, tracker, headers);

        await client.SearchAsync("cats", CancellationToken.None);

        Assert.Equal(42, tracker.Remaining);
    }

    [Fact]
    public async Task SearchAsync_WhenRateLimitHeaderAbsent_DoesNotUpdateTracker()
    {
        var tracker = new CapturingTracker();
        var client = CreateClient("""{ "results": [] }""", out _, tracker);

        await client.SearchAsync("cats", CancellationToken.None);

        Assert.Null(tracker.Remaining);
    }

    [Fact]
    public async Task SearchAsync_On429_UpdatesTrackerBeforeThrowing()
    {
        var tracker = new CapturingTracker();
        var headers = new Dictionary<string, string> { ["X-Ratelimit-Remaining"] = "0" };
        var client = CreateClient("", out _, tracker, headers, HttpStatusCode.TooManyRequests);

        await Assert.ThrowsAsync<HttpRequestException>(() =>
            client.SearchAsync("cats", CancellationToken.None));

        Assert.Equal(0, tracker.Remaining);
    }

    // ── existing behaviour ────────────────────────────────────────────────────

    [Fact]
    public async Task SearchAsync_ParsesResultsIntoTypedPhotos()
    {
        const string json = """
        {
          "results": [
            {
              "id": "abc123",
              "likes": 42,
              "urls": { "thumb": "https://img/abc/thumb", "small": "https://img/abc/small", "full": "https://img/abc/full" },
              "user": { "name": "Jane Doe", "links": { "html": "https://unsplash.com/@jane" } }
            }
          ]
        }
        """;
        var client = CreateClient(json, out _);

        var photos = await client.SearchAsync("cats", CancellationToken.None);

        var photo = Assert.Single(photos);
        Assert.Equal("abc123", photo.Id);
        Assert.Equal(42, photo.Likes);
        Assert.Equal("Jane Doe", photo.AuthorName);
        Assert.Equal("https://unsplash.com/@jane", photo.AuthorProfileUrl);
        Assert.Equal("https://img/abc/thumb", photo.ThumbnailUrl);
        Assert.Equal("https://img/abc/small", photo.SmallUrl);
        Assert.Equal("https://img/abc/full", photo.SourceUrl);
    }

    [Fact]
    public async Task SearchAsync_SendsAccessKeyAndQueryWithPerPage25()
    {
        var client = CreateClient("""{ "results": [] }""", out var handler);

        await client.SearchAsync("red pandas", CancellationToken.None);

        var request = Assert.IsType<HttpRequestMessage>(handler.LastRequest);
        Assert.Equal("Client-ID test-key", request.Headers.GetValues("Authorization").Single());
        var query = request.RequestUri!.Query;
        var parsed = System.Web.HttpUtility.ParseQueryString(query);
        Assert.Equal("red pandas", parsed["query"]);
        Assert.Equal("25", parsed["per_page"]);
    }

    [Fact]
    public async Task SearchAsync_WithEmptyResults_ReturnsEmptyList()
    {
        var client = CreateClient("""{ "results": [] }""", out _);

        var photos = await client.SearchAsync("nonexistentquery", CancellationToken.None);

        Assert.Empty(photos);
    }

    private static UnsplashSearchClient CreateClient(
        string responseJson,
        out RecordingHandler handler,
        IRateLimitTracker? tracker = null,
        IReadOnlyDictionary<string, string>? responseHeaders = null,
        HttpStatusCode statusCode = HttpStatusCode.OK)
    {
        handler = new RecordingHandler(responseJson, responseHeaders, statusCode);
        var http = new HttpClient(handler);
        var options = new UnsplashOptions
        {
            AccessKey = "test-key",
            BaseUrl = "https://api.unsplash.test",
        };
        return new UnsplashSearchClient(http, options, tracker ?? new CapturingTracker());
    }

    /// <summary>Captures the outgoing request and returns a canned JSON body.</summary>
    private sealed class RecordingHandler : HttpMessageHandler
    {
        private readonly string _responseJson;
        private readonly IReadOnlyDictionary<string, string>? _responseHeaders;
        private readonly HttpStatusCode _statusCode;

        public RecordingHandler(
            string responseJson,
            IReadOnlyDictionary<string, string>? responseHeaders = null,
            HttpStatusCode statusCode = HttpStatusCode.OK)
        {
            _responseJson = responseJson;
            _responseHeaders = responseHeaders;
            _statusCode = statusCode;
        }

        public HttpRequestMessage? LastRequest { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastRequest = request;
            var response = new HttpResponseMessage(_statusCode)
            {
                Content = new StringContent(_responseJson),
            };
            if (_responseHeaders is not null)
            {
                foreach (var (key, value) in _responseHeaders)
                    response.Headers.TryAddWithoutValidation(key, value);
            }
            return Task.FromResult(response);
        }
    }

    private sealed class CapturingTracker : IRateLimitTracker
    {
        public int? Remaining { get; private set; }
        public void Update(int remaining) => Remaining = remaining;
    }


}
