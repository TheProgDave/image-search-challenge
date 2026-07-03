using System.Collections.Concurrent;
using ImageSearch.Api.Models;

namespace ImageSearch.Api.Services;

/// <summary>
/// The single owner of the image-search job lifecycle: identity, background
/// execution under per-job DI scopes, the event log and its fold into
/// snapshots, terminal-status policy, cancellation/shutdown, publication to
/// the sink, and retention.
///
/// Invariants: jobs are registered before they are scheduled (a GET racing the
/// 202 can never miss); every state change flows through one write path that
/// appends the event, folds it into the snapshot, and fans out to the sink —
/// so <see cref="Find"/> and the live stream are projections of the same
/// records; exactly one terminal event per job, committed only here (never by
/// the pipeline); sink failures are logged and never fail a job.
/// </summary>
public sealed class SearchJobs : ISearchJobs, IHostedService
{
    private readonly ConcurrentDictionary<Guid, JobRecord> _jobs = new();
    private readonly CancellationTokenSource _stopping = new();
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IJobEventSink _sink;
    private readonly TimeProvider _time;
    private readonly JobOptions _options;
    private readonly ILogger<SearchJobs> _logger;

    public SearchJobs(
        IServiceScopeFactory scopeFactory,
        IJobEventSink sink,
        TimeProvider time,
        JobOptions options,
        ILogger<SearchJobs> logger)
    {
        _scopeFactory = scopeFactory;
        _sink = sink;
        _time = time;
        _options = options;
        _logger = logger;
    }

    public JobSnapshot Start(string query)
    {
        EvictExpired();

        var record = new JobRecord(
            new JobSnapshot(
                JobId: Guid.NewGuid(),
                Query: query,
                State: JobState.Running,
                Total: null,
                Images: [],
                Failures: [],
                Message: null,
                CreatedAt: _time.GetUtcNow(),
                FinishedAt: null),
            CancellationTokenSource.CreateLinkedTokenSource(_stopping.Token));

        var snapshot = record.Snapshot;

        // Register before scheduling so a Find racing the 202 can never miss.
        _jobs[snapshot.JobId] = record;
        record.Execution = Task.Run(() => ExecuteAsync(record));

        return snapshot;
    }

    public JobSnapshot? Find(Guid jobId)
    {
        if (!_jobs.TryGetValue(jobId, out var record))
            return null;

        lock (record.Gate)
        {
            if (IsExpired(record.Snapshot))
            {
                _jobs.TryRemove(jobId, out _);
                return null;
            }
            return record.Snapshot;
        }
    }

    // ── background execution ───────────────────────────────────────────────────

    private async Task ExecuteAsync(JobRecord record)
    {
        var jobId = record.Snapshot.JobId;
        var query = record.Snapshot.Query;
        (JobState State, string Message) outcome;

        try
        {
            outcome = await RunPipelineAsync(record, record.Cts.Token);
        }
        catch (OperationCanceledException) when (record.Cts.IsCancellationRequested)
        {
            outcome = (JobState.Cancelled, "Job cancelled: the server is shutting down.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled failure in job {JobId} for query {Query}", jobId, query);
            outcome = (JobState.Failed, $"Job failed unexpectedly: {ex.Message}");
        }
        finally
        {
            record.Cts.Dispose();
        }

        // The single terminal event — committed only here, never by the pipeline.
        Commit(record, (id, seq, at) => new JobCompleted(id, seq, at, outcome.State, outcome.Message));
    }

    private async Task<(JobState State, string Message)> RunPipelineAsync(
        JobRecord record, CancellationToken cancellationToken)
    {
        var jobId = record.Snapshot.JobId;
        var query = record.Snapshot.Query;

        await using var scope = _scopeFactory.CreateAsyncScope();
        var client = scope.ServiceProvider.GetRequiredService<IUnsplashSearchClient>();
        var downloader = scope.ServiceProvider.GetRequiredService<IImageDownloadService>();
        var resizer = scope.ServiceProvider.GetRequiredService<IImageResizeService>();
        var store = scope.ServiceProvider.GetRequiredService<IImageStore>();

        IReadOnlyList<UnsplashPhoto> photos;
        try
        {
            photos = await client.SearchAsync(query, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            return (JobState.Failed, $"Search failed: {ex.Message}");
        }

        var selected = ImageSelector.SelectTop(photos);
        Commit(record, (id, seq, at) => new JobStarted(id, seq, at, selected.Count));

        var succeeded = 0;
        var failed = 0;
        await Parallel.ForEachAsync(
            selected,
            new ParallelOptions
            {
                MaxDegreeOfParallelism = Math.Max(1, _options.MaxConcurrency),
                CancellationToken = cancellationToken,
            },
            async (photo, ct) =>
            {
                try
                {
                    var original = await downloader.DownloadAsync(photo.SourceUrl, ct);
                    var variants = resizer.Resize(original);
                    var urls = await store.SaveAsync(jobId, photo.Id, variants, ct);

                    var result = new ImageResult(
                        Id: photo.Id,
                        ThumbnailUrl: urls.ThumbnailUrl,
                        SmallUrl: urls.SmallUrl,
                        AuthorName: photo.AuthorName,
                        AuthorProfileUrl: photo.AuthorProfileUrl,
                        Likes: photo.Likes);

                    Interlocked.Increment(ref succeeded);
                    Commit(record, (id, seq, at) => new ImageProcessed(id, seq, at, result));
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    Interlocked.Increment(ref failed);
                    Commit(record, (id, seq, at) =>
                        new ImageFailed(id, seq, at, new ImageFailure(photo.Id, ex.Message)));
                }
            });

        return (DetermineState(succeeded, failed), BuildMessage(query, succeeded, failed));
    }

    // ── the single write path ──────────────────────────────────────────────────

    /// <summary>
    /// Appends the next event, folds it into the stored snapshot, and chains its
    /// publication — all under the record's lock, so state and stream can never
    /// disagree and per-job delivery follows Sequence order.
    /// </summary>
    private void Commit(JobRecord record, Func<Guid, int, DateTimeOffset, JobEvent> create)
    {
        lock (record.Gate)
        {
            if (record.Snapshot.State != JobState.Running)
                return; // already terminal — nothing may follow the terminal event

            var evt = create(record.Snapshot.JobId, ++record.Sequence, _time.GetUtcNow());
            record.Snapshot = Apply(record.Snapshot, evt);
            record.PublishTail = PublishAfterAsync(record.PublishTail, evt);
        }
    }

    private static JobSnapshot Apply(JobSnapshot snapshot, JobEvent evt) => evt switch
    {
        JobStarted e => snapshot with { Total = e.Total },
        ImageProcessed e => snapshot with { Images = [.. snapshot.Images, e.Result] },
        ImageFailed e => snapshot with { Failures = [.. snapshot.Failures, e.Failure] },
        JobCompleted e => snapshot with { State = e.State, Message = e.Message, FinishedAt = e.At },
        _ => snapshot,
    };

    // Publication is chained per job (never blocking the pipeline) and shielded
    // from shutdown so a terminal Cancelled event still reaches clients.
    private async Task PublishAfterAsync(Task previous, JobEvent evt)
    {
        await previous.ConfigureAwait(false);
        try
        {
            await _sink.PublishAsync(evt, CancellationToken.None).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to publish {EventType} for job {JobId}",
                evt.GetType().Name, evt.JobId);
        }
    }

    // ── terminal-status policy ─────────────────────────────────────────────────

    private static JobState DetermineState(int succeeded, int failed)
    {
        if (failed == 0) return JobState.Completed;
        return succeeded > 0 ? JobState.PartialSuccess : JobState.Failed;
    }

    private static string BuildMessage(string query, int succeeded, int failed)
    {
        if (succeeded == 0 && failed == 0)
            return $"No images found for \"{query}\".";

        return failed == 0
            ? $"Showing {succeeded} result(s) for \"{query}\"."
            : $"Showing {succeeded} of {succeeded + failed} result(s) for \"{query}\"; {failed} failed to load.";
    }

    // ── retention ──────────────────────────────────────────────────────────────

    private bool IsExpired(JobSnapshot snapshot) =>
        snapshot.FinishedAt is { } finished && _time.GetUtcNow() - finished >= _options.Retention;

    private void EvictExpired()
    {
        foreach (var (jobId, record) in _jobs)
        {
            lock (record.Gate)
            {
                if (IsExpired(record.Snapshot))
                    _jobs.TryRemove(jobId, out _);
            }
        }
    }

    // ── shutdown ───────────────────────────────────────────────────────────────

    public Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    /// <summary>
    /// Cancels every in-flight job, then drains briefly so each commits its
    /// terminal <see cref="JobState.Cancelled"/> event and the sink flushes —
    /// no zombie Running jobs, no silent death.
    /// </summary>
    public async Task StopAsync(CancellationToken cancellationToken)
    {
        await _stopping.CancelAsync();

        try
        {
            // Executions first (each commits its terminal event), then the
            // publish tails those commits chained.
            await Task.WhenAll(_jobs.Values.Select(r => r.Execution)).WaitAsync(cancellationToken);

            var tails = _jobs.Values.Select(r =>
            {
                lock (r.Gate) return r.PublishTail;
            });
            await Task.WhenAll(tails).WaitAsync(cancellationToken);
        }
        catch (OperationCanceledException)
        {
            // Host shutdown deadline hit; remaining work is abandoned.
        }
    }

    private sealed class JobRecord
    {
        public JobRecord(JobSnapshot snapshot, CancellationTokenSource cts)
        {
            Snapshot = snapshot;
            Cts = cts;
        }

        public readonly object Gate = new();
        public readonly CancellationTokenSource Cts;
        public JobSnapshot Snapshot;
        public int Sequence;
        public Task Execution = Task.CompletedTask;
        public Task PublishTail = Task.CompletedTask;
    }
}
