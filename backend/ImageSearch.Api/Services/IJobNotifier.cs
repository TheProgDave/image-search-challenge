using ImageSearch.Api.Models;

namespace ImageSearch.Api.Services;

public interface IJobNotifier
{
    Task NotifyJobStartedAsync(string connectionId, Guid jobId, int total, CancellationToken ct);
    Task NotifyImageProgressAsync(string connectionId, Guid jobId, ImageResult result, CancellationToken ct);
    Task NotifyImageFailureAsync(string connectionId, Guid jobId, ImageFailure failure, CancellationToken ct);
    Task NotifyJobCompleteAsync(string connectionId, Guid jobId, JobStatus status, string message, CancellationToken ct);
}
