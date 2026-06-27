using ImageSearch.Api.Models;

namespace ImageSearch.Api.Services;

/// <summary>
/// Coordinates a single search: fetches results via <see cref="IUnsplashSearchClient"/>,
/// selects the top images by like count, then downloads, resizes, and stores each
/// one under a bounded-concurrency fan-out, returning URLs to the served
/// thumbnail/small variants. Each image is processed in its own try/catch so one
/// failure never blocks or cancels the others, and an overall
/// <see cref="JobStatus"/> is derived from the mix of per-image outcomes.
/// </summary>
public sealed class ImageSearchOrchestrator : IImageSearchService
{
    private readonly IUnsplashSearchClient _client;
    private readonly IImageDownloadService _downloader;
    private readonly IImageResizeService _resizer;
    private readonly IImageStore _store;
    private readonly OrchestratorOptions _options;

    public ImageSearchOrchestrator(
        IUnsplashSearchClient client,
        IImageDownloadService downloader,
        IImageResizeService resizer,
        IImageStore store,
        OrchestratorOptions options)
    {
        _client = client;
        _downloader = downloader;
        _resizer = resizer;
        _store = store;
        _options = options;
    }

    public async Task<SearchResponse> SearchAsync(string query, CancellationToken cancellationToken)
    {
        IReadOnlyList<UnsplashPhoto> photos;
        try
        {
            photos = await _client.SearchAsync(query, cancellationToken);
        }
        catch (Exception ex)
        {
            // The search call itself failed (Unsplash down, rate-limited, etc.):
            // there are no per-image results to report — fail the whole job.
            return new SearchResponse(
                Success: false,
                Message: $"Search failed: {ex.Message}",
                Status: JobStatus.Failed,
                Images: [],
                Failures: []);
        }

        var selected = ImageSelector.SelectTop(photos);

        var jobId = Guid.NewGuid();

        // Fan out the per-image pipeline, capping how many run at once via
        // MaxDegreeOfParallelism. Each result is written back at its source index
        // so the output stays in selection (likes) order regardless of which
        // finished first.
        var outcomes = new ImageOutcome[selected.Count];
        await Parallel.ForEachAsync(
            selected.Select((photo, index) => (photo, index)),
            new ParallelOptions
            {
                MaxDegreeOfParallelism = Math.Max(1, _options.MaxConcurrency),
                CancellationToken = cancellationToken,
            },
            async (item, ct) => outcomes[item.index] = await ProcessImageAsync(jobId, item.photo, ct));

        var images = new List<ImageResult>(outcomes.Length);
        var failures = new List<ImageFailure>();
        foreach (var outcome in outcomes)
        {
            if (outcome.Result is not null)
            {
                images.Add(outcome.Result);
            }
            else if (outcome.Failure is not null)
            {
                failures.Add(outcome.Failure);
            }
        }

        var status = DetermineStatus(images.Count, failures.Count);
        var message = BuildMessage(query, images.Count, failures.Count);

        return new SearchResponse(
            Success: true,
            Message: message,
            Status: status,
            Images: images,
            Failures: failures);
    }

    /// <summary>
    /// Runs the download → resize → store pipeline for a single image. Any
    /// failure is caught and returned as an <see cref="ImageFailure"/> so one bad
    /// image never cancels the others; the concurrency cap is applied by the
    /// caller's <see cref="ParallelOptions.MaxDegreeOfParallelism"/>.
    /// </summary>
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

    /// <summary>Outcome of processing one image: exactly one field is non-null.</summary>
    private readonly record struct ImageOutcome(ImageResult? Result, ImageFailure? Failure);

    private static JobStatus DetermineStatus(int succeeded, int failed)
    {
        if (failed == 0)
        {
            // All selected images processed — or there were no matches at all.
            return JobStatus.Completed;
        }

        // At least one failure: PartialSuccess if anything got through, else Failed.
        return succeeded > 0 ? JobStatus.PartialSuccess : JobStatus.Failed;
    }

    private static string BuildMessage(string query, int succeeded, int failed)
    {
        if (succeeded == 0 && failed == 0)
        {
            return $"No images found for \"{query}\".";
        }

        return failed == 0
            ? $"Showing {succeeded} result(s) for \"{query}\"."
            : $"Showing {succeeded} of {succeeded + failed} result(s) for \"{query}\"; {failed} failed to load.";
    }
}
