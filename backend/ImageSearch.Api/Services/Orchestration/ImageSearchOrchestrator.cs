using ImageSearch.Api.Models;

namespace ImageSearch.Api.Services;

public sealed class ImageSearchOrchestrator : IImageSearchService
{
    private readonly IUnsplashSearchClient _client;
    private readonly IImageDownloadService _downloader;
    private readonly IImageResizeService _resizer;
    private readonly IImageStore _store;
    private readonly IJobNotifier _notifier;
    private readonly OrchestratorOptions _options;

    public ImageSearchOrchestrator(
        IUnsplashSearchClient client,
        IImageDownloadService downloader,
        IImageResizeService resizer,
        IImageStore store,
        IJobNotifier notifier,
        OrchestratorOptions options)
    {
        _client = client;
        _downloader = downloader;
        _resizer = resizer;
        _store = store;
        _notifier = notifier;
        _options = options;
    }

    public async Task RunAsync(Guid jobId, string query, string connectionId, CancellationToken cancellationToken)
    {
        IReadOnlyList<UnsplashPhoto> photos;
        try
        {
            photos = await _client.SearchAsync(query, cancellationToken);
        }
        catch (Exception ex)
        {
            await _notifier.NotifyJobCompleteAsync(
                connectionId, jobId, JobStatus.Failed, $"Search failed: {ex.Message}", cancellationToken);
            return;
        }

        var selected = ImageSelector.SelectTop(photos);

        await _notifier.NotifyJobStartedAsync(connectionId, jobId, selected.Count, cancellationToken);

        var outcomes = new ImageOutcome[selected.Count];
        await Parallel.ForEachAsync(
            selected.Select((photo, index) => (photo, index)),
            new ParallelOptions
            {
                MaxDegreeOfParallelism = Math.Max(1, _options.MaxConcurrency),
                CancellationToken = cancellationToken,
            },
            async (item, ct) =>
            {
                var outcome = await ProcessImageAsync(jobId, item.photo, ct);
                outcomes[item.index] = outcome;

                if (outcome.Result is not null)
                    await _notifier.NotifyImageProgressAsync(connectionId, jobId, outcome.Result, ct);
                else if (outcome.Failure is not null)
                    await _notifier.NotifyImageFailureAsync(connectionId, jobId, outcome.Failure, ct);
            });

        var succeeded = outcomes.Count(o => o.Result is not null);
        var failed = outcomes.Count(o => o.Failure is not null);

        var status = DetermineStatus(succeeded, failed);
        var message = BuildMessage(query, succeeded, failed);

        await _notifier.NotifyJobCompleteAsync(connectionId, jobId, status, message, cancellationToken);
    }

    private async Task<ImageOutcome> ProcessImageAsync(
        Guid jobId, UnsplashPhoto photo, CancellationToken cancellationToken)
    {
        try
        {
            var original = await _downloader.DownloadAsync(photo.SourceUrl, cancellationToken);
            var variants = _resizer.Resize(original);
            var urls = await _store.SaveAsync(jobId, photo.Id, variants, cancellationToken);

            return new ImageOutcome(new ImageResult(
                Id: photo.Id,
                ThumbnailUrl: urls.ThumbnailUrl,
                SmallUrl: urls.SmallUrl,
                AuthorName: photo.AuthorName,
                AuthorProfileUrl: photo.AuthorProfileUrl,
                Likes: photo.Likes), Failure: null);
        }
        catch (Exception ex)
        {
            return new ImageOutcome(Result: null, new ImageFailure(photo.Id, ex.Message));
        }
    }

    private readonly record struct ImageOutcome(ImageResult? Result, ImageFailure? Failure);

    private static JobStatus DetermineStatus(int succeeded, int failed)
    {
        if (failed == 0) return JobStatus.Completed;
        return succeeded > 0 ? JobStatus.PartialSuccess : JobStatus.Failed;
    }

    private static string BuildMessage(string query, int succeeded, int failed)
    {
        if (succeeded == 0 && failed == 0)
            return $"No images found for \"{query}\".";

        return failed == 0
            ? $"Showing {succeeded} result(s) for \"{query}\"."
            : $"Showing {succeeded} of {succeeded + failed} result(s) for \"{query}\"; {failed} failed to load.";
    }
}
