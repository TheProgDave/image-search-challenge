using System.Collections.Concurrent;
using System.Net;
using ImageSearch.Api.Models;
using ImageSearch.Api.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using SkiaSharp;

namespace ImageSearch.Tests;

/// <summary>
/// Boundary tests: the real module (real coordinator, real resizer, real store
/// on a temp dir) with a fake Unsplash client, a stub HTTP handler for
/// downloads, and a recording sink. Everything is asserted through Start /
/// Find and the sink's recorded events — never through internal seams — so
/// these tests survive internal refactors.
/// </summary>
public sealed class SearchJobsTests : IDisposable
{
    private static readonly TimeSpan TestTimeout = TimeSpan.FromSeconds(15);
    private static readonly byte[] JpegBytes = CreateImageBytes(64, 48);

    private readonly string _tempDir =
        Directory.CreateTempSubdirectory("imagesearch-jobs-tests-").FullName;

    public void Dispose() => Directory.Delete(_tempDir, recursive: true);

    private static UnsplashPhoto Photo(string id, int likes = 0) =>
        new(id, likes, "Author " + id, $"https://unsplash.com/@{id}", $"https://img/{id}/full");

    // ── happy path ─────────────────────────────────────────────────────────────

    [Fact]
    public async Task Start_WhenAllImagesSucceed_FindShowsCompletedAndFilesExistOnDisk()
    {
        var (jobs, sink, _) = BuildJobs(new FakeSearchClient([Photo("a", 30), Photo("b", 20), Photo("c", 10)]));

        var job = jobs.Start("cats");
        await sink.WhenCompleted(job.JobId).WaitAsync(TestTimeout);

        var snapshot = jobs.Find(job.JobId);
        Assert.NotNull(snapshot);
        Assert.Equal(JobState.Completed, snapshot.State);
        Assert.Equal(3, snapshot.Total);
        Assert.Equal(3, snapshot.Images.Count);
        Assert.Empty(snapshot.Failures);
        Assert.Equal("Showing 3 result(s) for \"cats\".", snapshot.Message);
        Assert.NotNull(snapshot.FinishedAt);

        foreach (var id in new[] { "a", "b", "c" })
        {
            Assert.True(File.Exists(Path.Combine(_tempDir, job.JobId.ToString(), $"{id}_small.jpg")));
            Assert.True(File.Exists(Path.Combine(_tempDir, job.JobId.ToString(), $"{id}_thumb.jpg")));
        }
    }

    [Fact]
    public async Task Start_WhenNoResults_FindShowsCompletedEmpty()
    {
        var (jobs, sink, _) = BuildJobs(new FakeSearchClient([]));

        var job = jobs.Start("nonexistent");
        await sink.WhenCompleted(job.JobId).WaitAsync(TestTimeout);

        var snapshot = jobs.Find(job.JobId);
        Assert.NotNull(snapshot);
        Assert.Equal(JobState.Completed, snapshot.State);
        Assert.Equal(0, snapshot.Total);
        Assert.Equal("No images found for \"nonexistent\".", snapshot.Message);
    }

    // ── failure paths ──────────────────────────────────────────────────────────

    [Fact]
    public async Task Start_WhenOneDownloadFails_FindShowsPartialSuccessWithThatFailure()
    {
        var (jobs, sink, _) = BuildJobs(
            new FakeSearchClient([Photo("a", 30), Photo("b", 20), Photo("c", 10)]),
            onDownload: request => request.RequestUri!.AbsolutePath.Contains("/b/")
                ? Respond(HttpStatusCode.InternalServerError)
                : Respond(HttpStatusCode.OK));

        var job = jobs.Start("cats");
        await sink.WhenCompleted(job.JobId).WaitAsync(TestTimeout);

        var snapshot = jobs.Find(job.JobId);
        Assert.NotNull(snapshot);
        Assert.Equal(JobState.PartialSuccess, snapshot.State);
        Assert.Equal("b", Assert.Single(snapshot.Failures).Id);
        Assert.Equal(new[] { "a", "c" }, snapshot.Images.Select(i => i.Id).Order());
        Assert.Equal("Showing 2 of 3 result(s) for \"cats\"; 1 failed to load.", snapshot.Message);
    }

    [Fact]
    public async Task Start_WhenEveryImageFails_FindShowsFailed()
    {
        var (jobs, sink, _) = BuildJobs(
            new FakeSearchClient([Photo("a"), Photo("b")]),
            onDownload: _ => Respond(HttpStatusCode.NotFound));

        var job = jobs.Start("cats");
        await sink.WhenCompleted(job.JobId).WaitAsync(TestTimeout);

        var snapshot = jobs.Find(job.JobId);
        Assert.NotNull(snapshot);
        Assert.Equal(JobState.Failed, snapshot.State);
        Assert.Empty(snapshot.Images);
        Assert.Equal(2, snapshot.Failures.Count);
    }

    [Fact]
    public async Task Start_WhenSearchItselfFails_JobIsFailedButStillQueryable()
    {
        var (jobs, sink, _) = BuildJobs(new FakeSearchClient(new HttpRequestException("Unsplash is down")));

        var job = jobs.Start("cats");
        await sink.WhenCompleted(job.JobId).WaitAsync(TestTimeout);

        var snapshot = jobs.Find(job.JobId);
        Assert.NotNull(snapshot);
        Assert.Equal(JobState.Failed, snapshot.State);
        Assert.StartsWith("Search failed:", snapshot.Message);
        Assert.Null(snapshot.Total);
        Assert.Empty(snapshot.Images);
    }

    // ── registration race ──────────────────────────────────────────────────────

    [Fact]
    public async Task Start_FindResolvesImmediately_EvenWhileTheSearchIsStillRunning()
    {
        var searchStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseSearch = new TaskCompletionSource<IReadOnlyList<UnsplashPhoto>>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var (jobs, sink, _) = BuildJobs(new FakeSearchClient(() =>
        {
            searchStarted.TrySetResult();
            return releaseSearch.Task;
        }));

        var job = jobs.Start("cats");

        var snapshot = jobs.Find(job.JobId);
        Assert.NotNull(snapshot);
        Assert.Equal(JobState.Running, snapshot.State);
        Assert.Equal("cats", snapshot.Query);

        await searchStarted.Task.WaitAsync(TestTimeout);
        releaseSearch.SetResult([]);
        await sink.WhenCompleted(job.JobId).WaitAsync(TestTimeout);
    }

    // ── concurrency ────────────────────────────────────────────────────────────

    [Fact]
    public async Task Start_NeverDownloadsMoreImagesAtOnceThanTheConfiguredLimit()
    {
        const int maxConcurrency = 2;
        var current = 0;
        var peak = 0;
        var gate = new object();
        var reachedLimit = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var (jobs, sink, _) = BuildJobs(
            new FakeSearchClient(Enumerable.Range(0, 6).Select(i => Photo($"p{i}")).ToArray()),
            onDownload: async _ =>
            {
                var inFlight = Interlocked.Increment(ref current);
                lock (gate) { peak = Math.Max(peak, inFlight); }
                if (inFlight >= maxConcurrency)
                    reachedLimit.TrySetResult();

                await Task.WhenAny(reachedLimit.Task, Task.Delay(500));
                Interlocked.Decrement(ref current);
                return await Respond(HttpStatusCode.OK);
            },
            maxConcurrency: maxConcurrency);

        var job = jobs.Start("cats");
        await sink.WhenCompleted(job.JobId).WaitAsync(TestTimeout);

        Assert.Equal(maxConcurrency, peak);
        Assert.Equal(6, jobs.Find(job.JobId)!.Images.Count);
    }

    // ── retention ──────────────────────────────────────────────────────────────

    [Fact]
    public async Task Find_AfterTheRetentionWindow_ReturnsNull()
    {
        var retention = TimeSpan.FromMinutes(5);
        var (jobs, sink, time) = BuildJobs(new FakeSearchClient([Photo("a")]), retention: retention);

        var job = jobs.Start("cats");
        await sink.WhenCompleted(job.JobId).WaitAsync(TestTimeout);
        Assert.NotNull(jobs.Find(job.JobId));

        time.Advance(retention + TimeSpan.FromSeconds(1));

        Assert.Null(jobs.Find(job.JobId));
    }

    // ── delivery contract ──────────────────────────────────────────────────────

    [Fact]
    public async Task Events_ArriveInSequenceOrder_JobStartedFirst_ExactlyOneJobCompletedLast()
    {
        var (jobs, sink, _) = BuildJobs(
            new FakeSearchClient([Photo("a", 30), Photo("b", 20), Photo("c", 10)]),
            onDownload: request => request.RequestUri!.AbsolutePath.Contains("/b/")
                ? Respond(HttpStatusCode.InternalServerError)
                : Respond(HttpStatusCode.OK));

        var job = jobs.Start("cats");
        await sink.WhenCompleted(job.JobId).WaitAsync(TestTimeout);

        var events = sink.EventsFor(job.JobId);
        Assert.Equal(Enumerable.Range(1, events.Count), events.Select(e => e.Sequence));
        Assert.IsType<JobStarted>(events.First());
        Assert.IsType<JobCompleted>(events.Last());
        Assert.Single(events.OfType<JobCompleted>());
        Assert.Equal(2, events.OfType<ImageProcessed>().Count());
        Assert.Single(events.OfType<ImageFailed>());
        Assert.All(events, e => Assert.Equal(job.JobId, e.JobId));
    }

    // ── harness ────────────────────────────────────────────────────────────────

    private (SearchJobs Jobs, RecordingSink Sink, FakeTime Time) BuildJobs(
        IUnsplashSearchClient client,
        Func<HttpRequestMessage, Task<HttpResponseMessage>>? onDownload = null,
        int maxConcurrency = 3,
        TimeSpan? retention = null)
    {
        var services = new ServiceCollection();
        services.AddSingleton(client);
        services.AddSingleton<IImageDownloadService>(new ImageDownloadService(
            new HttpClient(new StubHttpHandler(onDownload ?? (_ => Respond(HttpStatusCode.OK))))));
        services.AddSingleton<IImageResizeService, ImageResizeService>();
        services.AddSingleton<IImageStore>(new ImageStore(new ImageStorageOptions { RootPath = _tempDir }));

        var sink = new RecordingSink();
        var time = new FakeTime();
        var jobs = new SearchJobs(
            services.BuildServiceProvider().GetRequiredService<IServiceScopeFactory>(),
            sink,
            time,
            new JobOptions
            {
                MaxConcurrency = maxConcurrency,
                Retention = retention ?? TimeSpan.FromMinutes(30),
            },
            NullLogger<SearchJobs>.Instance);

        return (jobs, sink, time);
    }

    private static Task<HttpResponseMessage> Respond(HttpStatusCode status) =>
        Task.FromResult(new HttpResponseMessage(status)
        {
            Content = new ByteArrayContent(status == HttpStatusCode.OK ? JpegBytes : []),
        });

    private static byte[] CreateImageBytes(int width, int height)
    {
        using var bitmap = new SKBitmap(width, height);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.CornflowerBlue);
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Jpeg, 90);
        return data.ToArray();
    }

    // ── fakes ──────────────────────────────────────────────────────────────────

    private sealed class RecordingSink : IJobEventSink
    {
        private readonly object _gate = new();
        private readonly List<JobEvent> _events = [];
        private readonly ConcurrentDictionary<Guid, TaskCompletionSource> _completions = new();

        public IReadOnlyList<JobEvent> EventsFor(Guid jobId)
        {
            lock (_gate) return _events.Where(e => e.JobId == jobId).ToList();
        }

        public Task WhenCompleted(Guid jobId) => Completion(jobId).Task;

        public ValueTask PublishAsync(JobEvent evt, CancellationToken ct)
        {
            lock (_gate) _events.Add(evt);
            if (evt is JobCompleted)
                Completion(evt.JobId).TrySetResult();
            return ValueTask.CompletedTask;
        }

        private TaskCompletionSource Completion(Guid jobId) =>
            _completions.GetOrAdd(jobId,
                _ => new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously));
    }

    private sealed class FakeSearchClient : IUnsplashSearchClient
    {
        private readonly Func<Task<IReadOnlyList<UnsplashPhoto>>> _search;

        public FakeSearchClient(IReadOnlyList<UnsplashPhoto> photos) =>
            _search = () => Task.FromResult(photos);

        public FakeSearchClient(Exception error) =>
            _search = () => Task.FromException<IReadOnlyList<UnsplashPhoto>>(error);

        public FakeSearchClient(Func<Task<IReadOnlyList<UnsplashPhoto>>> search) => _search = search;

        public Task<IReadOnlyList<UnsplashPhoto>> SearchAsync(string query, CancellationToken ct) => _search();
    }

    private sealed class StubHttpHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, Task<HttpResponseMessage>> _respond;

        public StubHttpHandler(Func<HttpRequestMessage, Task<HttpResponseMessage>> respond) =>
            _respond = respond;

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken) => _respond(request);
    }

    private sealed class FakeTime : TimeProvider
    {
        private readonly object _gate = new();
        private DateTimeOffset _now = DateTimeOffset.UtcNow;

        public override DateTimeOffset GetUtcNow()
        {
            lock (_gate) return _now;
        }

        public void Advance(TimeSpan by)
        {
            lock (_gate) _now += by;
        }
    }
}
