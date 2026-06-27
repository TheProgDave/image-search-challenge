using ImageSearch.Api.Models;
using ImageSearch.Api.Services;

namespace ImageSearch.Tests;

public class ImageSearchOrchestratorTests
{
    private static readonly Guid JobId = Guid.Parse("00000000-0000-0000-0000-000000000001");
    private const string ConnId = "conn-1";

    private static UnsplashPhoto Photo(string id, int likes = 0) =>
        new(id, likes, "Author " + id, $"https://unsplash.com/@{id}",
            $"https://img/{id}/thumb", $"https://img/{id}/small", $"https://img/{id}/full");

    // ── tracer bullet ──────────────────────────────────────────────────────────

    [Fact]
    public async Task RunAsync_WhenAllImagesSucceed_NotifiesCompleted()
    {
        var notifier = new FakeJobNotifier();
        var orchestrator = BuildOrchestrator(new FakeSearchClient([Photo("a", 30)]), notifier: notifier);

        await orchestrator.RunAsync(JobId, "cats", ConnId, CancellationToken.None);

        var done = Assert.Single(notifier.CompleteCalls);
        Assert.Equal(JobId, done.JobId);
        Assert.Equal(ConnId, done.ConnectionId);
        Assert.Equal(JobStatus.Completed, done.Status);
    }

    [Fact]
    public async Task RunAsync_NotifiesJobStartedWithTotalImageCount()
    {
        var notifier = new FakeJobNotifier();
        var photos = new[] { Photo("a", 30), Photo("b", 20), Photo("c", 10) };

        await BuildOrchestrator(new FakeSearchClient(photos), notifier: notifier)
            .RunAsync(JobId, "cats", ConnId, CancellationToken.None);

        var started = Assert.Single(notifier.StartedCalls);
        Assert.Equal(ConnId, started.ConnectionId);
        Assert.Equal(3, started.Total);
    }

    // ── per-image progress notifications ──────────────────────────────────────

    [Fact]
    public async Task RunAsync_ImageResultCarriesAttributionFromUnsplashPhoto()
    {
        var notifier = new FakeJobNotifier();
        var photo = Photo("abc", likes: 99) with
        {
            AuthorName = "Jane Doe",
            AuthorProfileUrl = "https://unsplash.com/@jane",
        };
        await BuildOrchestrator(new FakeSearchClient([photo]), notifier: notifier)
            .RunAsync(JobId, "cats", ConnId, CancellationToken.None);

        var result = Assert.Single(notifier.ProgressCalls).Result;
        Assert.Equal("Jane Doe", result.AuthorName);
        Assert.Equal("https://unsplash.com/@jane", result.AuthorProfileUrl);
        Assert.Equal(99, result.Likes);
    }

    [Fact]
    public async Task RunAsync_NotifiesProgressForEachSuccessfulImage()
    {
        var notifier = new FakeJobNotifier();
        var photos = new[] { Photo("a", 30), Photo("b", 20) };
        var orchestrator = BuildOrchestrator(new FakeSearchClient(photos), notifier: notifier);

        await orchestrator.RunAsync(JobId, "cats", ConnId, CancellationToken.None);

        Assert.Equal(2, notifier.ProgressCalls.Count);
        Assert.All(notifier.ProgressCalls, c =>
        {
            Assert.Equal(JobId, c.JobId);
            Assert.Equal(ConnId, c.ConnectionId);
        });
        Assert.Equal(new[] { "a", "b" }.Order(), notifier.ProgressCalls.Select(c => c.Result.Id).Order());
    }

    [Fact]
    public async Task RunAsync_NotifiesFailureForEachFailedImage()
    {
        var notifier = new FakeJobNotifier();
        var photos = new[] { Photo("a", 30), Photo("b", 20) };
        var downloader = new FakeDownloader((_, _) =>
            Task.FromException<byte[]>(new HttpRequestException("gone")));

        var orchestrator = BuildOrchestrator(new FakeSearchClient(photos),
            downloader: downloader, notifier: notifier);

        await orchestrator.RunAsync(JobId, "cats", ConnId, CancellationToken.None);

        Assert.Equal(2, notifier.FailureCalls.Count);
        Assert.All(notifier.FailureCalls, c =>
        {
            Assert.Equal(JobId, c.JobId);
            Assert.Equal(ConnId, c.ConnectionId);
        });
        Assert.Equal(new[] { "a", "b" }.Order(), notifier.FailureCalls.Select(c => c.Failure.Id).Order());
    }

    // ── overall status derivation via notifier ─────────────────────────────────

    [Fact]
    public async Task RunAsync_WhenOneImageFails_NotifiesPartialSuccess()
    {
        var notifier = new FakeJobNotifier();
        var photos = new[] { Photo("a", 30), Photo("b", 20), Photo("c", 10) };
        var downloader = new FakeDownloader((url, _) =>
            url.Contains("/b/")
                ? Task.FromException<byte[]>(new HttpRequestException("download failed"))
                : Task.FromResult(new byte[] { 1 }));

        await BuildOrchestrator(new FakeSearchClient(photos),
                downloader: downloader, notifier: notifier)
            .RunAsync(JobId, "cats", ConnId, CancellationToken.None);

        Assert.Equal(JobStatus.PartialSuccess, Assert.Single(notifier.CompleteCalls).Status);
        Assert.Equal(2, notifier.ProgressCalls.Count);
        Assert.Equal("b", Assert.Single(notifier.FailureCalls).Failure.Id);
    }

    [Fact]
    public async Task RunAsync_WhenEveryImageFails_NotifiesFailed()
    {
        var notifier = new FakeJobNotifier();
        var photos = new[] { Photo("a"), Photo("b") };
        var downloader = new FakeDownloader((_, _) =>
            Task.FromException<byte[]>(new HttpRequestException("gone")));

        await BuildOrchestrator(new FakeSearchClient(photos),
                downloader: downloader, notifier: notifier)
            .RunAsync(JobId, "cats", ConnId, CancellationToken.None);

        Assert.Equal(JobStatus.Failed, Assert.Single(notifier.CompleteCalls).Status);
        Assert.Empty(notifier.ProgressCalls);
        Assert.Equal(2, notifier.FailureCalls.Count);
    }

    [Fact]
    public async Task RunAsync_WhenSearchItselfFails_NotifiesFailedImmediately()
    {
        var notifier = new FakeJobNotifier();
        var client = new FakeSearchClient(new HttpRequestException("Unsplash is down"));

        await BuildOrchestrator(client, notifier: notifier)
            .RunAsync(JobId, "cats", ConnId, CancellationToken.None);

        var done = Assert.Single(notifier.CompleteCalls);
        Assert.Equal(JobStatus.Failed, done.Status);
        Assert.Empty(notifier.ProgressCalls);
        Assert.Empty(notifier.FailureCalls);
    }

    [Fact]
    public async Task RunAsync_WhenNoResults_NotifiesCompletedEmpty()
    {
        var notifier = new FakeJobNotifier();

        await BuildOrchestrator(new FakeSearchClient(Array.Empty<UnsplashPhoto>()), notifier: notifier)
            .RunAsync(JobId, "nonexistent", ConnId, CancellationToken.None);

        Assert.Equal(JobStatus.Completed, Assert.Single(notifier.CompleteCalls).Status);
        Assert.Empty(notifier.ProgressCalls);
        Assert.Empty(notifier.FailureCalls);
    }

    [Fact]
    public async Task RunAsync_NeverRunsMoreImagesAtOnceThanTheConfiguredLimit()
    {
        const int maxConcurrency = 3;
        var photos = Enumerable.Range(0, 6).Select(i => Photo($"p{i}")).ToArray();

        var current = 0;
        var peak = 0;
        var gate = new object();
        var reachedLimit = new TaskCompletionSource();

        var downloader = new FakeDownloader(async (_, ct) =>
        {
            var inFlight = Interlocked.Increment(ref current);
            lock (gate) { peak = Math.Max(peak, inFlight); }

            if (inFlight >= maxConcurrency)
                reachedLimit.TrySetResult();

            await Task.WhenAny(reachedLimit.Task, Task.Delay(500, ct));
            Interlocked.Decrement(ref current);
            return new byte[] { 1 };
        });

        var notifier = new FakeJobNotifier();
        await BuildOrchestrator(new FakeSearchClient(photos),
                downloader: downloader, notifier: notifier, maxConcurrency: maxConcurrency)
            .RunAsync(JobId, "cats", ConnId, CancellationToken.None);

        Assert.Equal(maxConcurrency, peak);
        Assert.Equal(JobStatus.Completed, Assert.Single(notifier.CompleteCalls).Status);
        Assert.Equal(6, notifier.ProgressCalls.Count);
    }

    // ── helpers ───────────────────────────────────────────────────────────────

    private static ImageSearchOrchestrator BuildOrchestrator(
        IUnsplashSearchClient client,
        IImageDownloadService? downloader = null,
        IImageResizeService? resizer = null,
        IJobNotifier? notifier = null,
        int maxConcurrency = 3)
    {
        return new ImageSearchOrchestrator(
            client,
            downloader ?? new FakeDownloader(),
            resizer ?? new FakeResizer(),
            new FakeStore(),
            notifier ?? new FakeJobNotifier(),
            new OrchestratorOptions { MaxConcurrency = maxConcurrency });
    }

    // ── fakes ─────────────────────────────────────────────────────────────────

    private sealed class FakeJobNotifier : IJobNotifier
    {
        public record StartedCall(string ConnectionId, Guid JobId, int Total);
        public record ProgressCall(string ConnectionId, Guid JobId, ImageResult Result);
        public record FailureCall(string ConnectionId, Guid JobId, ImageFailure Failure);
        public record CompleteCall(string ConnectionId, Guid JobId, JobStatus Status, string Message);

        // The orchestrator calls these from concurrent tasks; use locks so List<T>
        // additions are safe even under Parallel.ForEachAsync.
        private readonly object _gate = new();
        public List<StartedCall> StartedCalls { get; } = [];
        public List<ProgressCall> ProgressCalls { get; } = [];
        public List<FailureCall> FailureCalls { get; } = [];
        public List<CompleteCall> CompleteCalls { get; } = [];

        public Task NotifyJobStartedAsync(string connectionId, Guid jobId, int total, CancellationToken ct)
        {
            lock (_gate) StartedCalls.Add(new(connectionId, jobId, total));
            return Task.CompletedTask;
        }

        public Task NotifyImageProgressAsync(string connectionId, Guid jobId, ImageResult result, CancellationToken ct)
        {
            lock (_gate) ProgressCalls.Add(new(connectionId, jobId, result));
            return Task.CompletedTask;
        }

        public Task NotifyImageFailureAsync(string connectionId, Guid jobId, ImageFailure failure, CancellationToken ct)
        {
            lock (_gate) FailureCalls.Add(new(connectionId, jobId, failure));
            return Task.CompletedTask;
        }

        public Task NotifyJobCompleteAsync(string connectionId, Guid jobId, JobStatus status, string message, CancellationToken ct)
        {
            lock (_gate) CompleteCalls.Add(new(connectionId, jobId, status, message));
            return Task.CompletedTask;
        }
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
        public ResizedImages Resize(byte[] original) => new(original, original);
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
