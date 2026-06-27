using ImageSearch.Api.Models;
using ImageSearch.Api.Services;

namespace ImageSearch.Tests;

public class ImageSearchOrchestratorTests
{
    private static UnsplashPhoto Photo(string id, int likes = 0) =>
        new(id, likes, "Author " + id, $"https://unsplash.com/@{id}",
            $"https://img/{id}/thumb", $"https://img/{id}/small", $"https://img/{id}/full");

    [Fact]
    public async Task SearchAsync_WhenAllImagesSucceed_ReturnsCompletedWithEveryImage()
    {
        var photos = new[] { Photo("a", 30), Photo("b", 20), Photo("c", 10) };
        var orchestrator = BuildOrchestrator(new FakeSearchClient(photos));

        var response = await orchestrator.SearchAsync("cats", CancellationToken.None);

        Assert.Equal(JobStatus.Completed, response.Status);
        Assert.Equal(new[] { "a", "b", "c" }, response.Images.Select(i => i.Id));
        Assert.Empty(response.Failures);
    }

    [Fact]
    public async Task SearchAsync_WhenOneImageFails_StillReturnsOthersAndReportsPartialSuccess()
    {
        var photos = new[] { Photo("a", 30), Photo("b", 20), Photo("c", 10) };
        // Photo "b" fails to download; "a" and "c" succeed.
        var downloader = new FakeDownloader((url, _) =>
            url.Contains("/b/")
                ? Task.FromException<byte[]>(new HttpRequestException("download failed"))
                : Task.FromResult(new byte[] { 1 }));

        var response = await BuildOrchestrator(new FakeSearchClient(photos), downloader)
            .SearchAsync("cats", CancellationToken.None);

        Assert.Equal(JobStatus.PartialSuccess, response.Status);
        Assert.Equal(new[] { "a", "c" }, response.Images.Select(i => i.Id));
        Assert.Equal("b", Assert.Single(response.Failures).Id);
    }

    [Fact]
    public async Task SearchAsync_WhenEveryImageFails_ReportsFailedWithNoImages()
    {
        var photos = new[] { Photo("a"), Photo("b") };
        var downloader = new FakeDownloader((_, _) =>
            Task.FromException<byte[]>(new HttpRequestException("download failed")));

        var response = await BuildOrchestrator(new FakeSearchClient(photos), downloader)
            .SearchAsync("cats", CancellationToken.None);

        Assert.Equal(JobStatus.Failed, response.Status);
        Assert.Empty(response.Images);
        Assert.Equal(2, response.Failures.Count);
    }

    [Fact]
    public async Task SearchAsync_WhenSearchItselfFails_ReportsFailedWithErrorEnvelope()
    {
        var client = new FakeSearchClient(new HttpRequestException("Unsplash is down"));

        var response = await BuildOrchestrator(client).SearchAsync("cats", CancellationToken.None);

        Assert.False(response.Success);
        Assert.Equal(JobStatus.Failed, response.Status);
        Assert.Empty(response.Images);
        Assert.Empty(response.Failures);
    }

    [Fact]
    public async Task SearchAsync_WhenNoResults_ReportsCompletedNotFailed()
    {
        var response = await BuildOrchestrator(new FakeSearchClient(Array.Empty<UnsplashPhoto>()))
            .SearchAsync("nonexistent", CancellationToken.None);

        // A legitimate zero-match search is a friendly empty result, not a failure.
        Assert.True(response.Success);
        Assert.Equal(JobStatus.Completed, response.Status);
        Assert.Empty(response.Images);
        Assert.Empty(response.Failures);
    }

    [Fact]
    public async Task SearchAsync_NeverRunsMoreImagesAtOnceThanTheConfiguredLimit()
    {
        const int maxConcurrency = 3;
        var photos = Enumerable.Range(0, 6).Select(i => Photo($"p{i}")).ToArray();

        var current = 0;
        var peak = 0;
        var gate = new object();
        // Released once the limit is in flight, so the GREEN case resolves fast;
        // the timeout keeps a sequential (broken) implementation from hanging.
        var reachedLimit = new TaskCompletionSource();

        var downloader = new FakeDownloader(async (_, ct) =>
        {
            var inFlight = Interlocked.Increment(ref current);
            lock (gate)
            {
                peak = Math.Max(peak, inFlight);
            }

            if (inFlight >= maxConcurrency)
            {
                reachedLimit.TrySetResult();
            }

            await Task.WhenAny(reachedLimit.Task, Task.Delay(500, ct));
            Interlocked.Decrement(ref current);
            return new byte[] { 1 };
        });

        var response = await BuildOrchestrator(
                new FakeSearchClient(photos), downloader, maxConcurrency: maxConcurrency)
            .SearchAsync("cats", CancellationToken.None);

        Assert.Equal(maxConcurrency, peak);
        Assert.Equal(JobStatus.Completed, response.Status);
        Assert.Equal(6, response.Images.Count);
    }

    private static ImageSearchOrchestrator BuildOrchestrator(
        IUnsplashSearchClient client,
        IImageDownloadService? downloader = null,
        IImageResizeService? resizer = null,
        int maxConcurrency = 3)
    {
        return new ImageSearchOrchestrator(
            client,
            downloader ?? new FakeDownloader(),
            resizer ?? new FakeResizer(),
            new FakeStore(),
            new OrchestratorOptions { MaxConcurrency = maxConcurrency });
    }

    private sealed class FakeSearchClient : IUnsplashSearchClient
    {
        private readonly IReadOnlyList<UnsplashPhoto> _photos;
        private readonly Exception? _error;

        public FakeSearchClient(IReadOnlyList<UnsplashPhoto> photos) => _photos = photos;

        public FakeSearchClient(Exception error)
        {
            _error = error;
            _photos = [];
        }

        public Task<IReadOnlyList<UnsplashPhoto>> SearchAsync(string query, CancellationToken ct) =>
            _error is not null
                ? Task.FromException<IReadOnlyList<UnsplashPhoto>>(_error)
                : Task.FromResult(_photos);
    }

    private sealed class FakeDownloader : IImageDownloadService
    {
        private readonly Func<string, CancellationToken, Task<byte[]>> _onDownload;

        public FakeDownloader(Func<string, CancellationToken, Task<byte[]>>? onDownload = null) =>
            _onDownload = onDownload ?? ((_, _) => Task.FromResult(new byte[] { 1 }));

        public Task<byte[]> DownloadAsync(string url, CancellationToken ct) => _onDownload(url, ct);
    }

    private sealed class FakeResizer : IImageResizeService
    {
        private readonly Func<byte[], ResizedImages>? _onResize;

        public FakeResizer(Func<byte[], ResizedImages>? onResize = null) => _onResize = onResize;

        public ResizedImages Resize(byte[] original) =>
            _onResize?.Invoke(original) ?? new ResizedImages(original, original);
    }

    private sealed class FakeStore : IImageStore
    {
        public Task<StoredImageUrls> SaveAsync(
            Guid jobId, string photoId, ResizedImages variants, CancellationToken ct) =>
            Task.FromResult(new StoredImageUrls(
                $"/images/{jobId}/{photoId}_small.jpg",
                $"/images/{jobId}/{photoId}_thumb.jpg"));
    }
}
