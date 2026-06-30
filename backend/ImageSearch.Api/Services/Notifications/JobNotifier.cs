using ImageSearch.Api.Hubs;
using ImageSearch.Api.Models;
using Microsoft.AspNetCore.SignalR;

namespace ImageSearch.Api.Services;

public sealed class JobNotifier : IJobNotifier
{
    private readonly IHubContext<ProgressHub> _hub;

    public JobNotifier(IHubContext<ProgressHub> hub) => _hub = hub;

    public Task NotifyJobStartedAsync(string connectionId, Guid jobId, int total, CancellationToken ct) =>
        _hub.Clients.Client(connectionId).SendAsync("jobStarted", new { jobId, total }, ct);

    public Task NotifyImageProgressAsync(string connectionId, Guid jobId, ImageResult result, CancellationToken ct) =>
        _hub.Clients.Client(connectionId).SendAsync("imageProgress", new
        {
            jobId,
            type = "success",
            result
        }, ct);

    public Task NotifyImageFailureAsync(string connectionId, Guid jobId, ImageFailure failure, CancellationToken ct) =>
        _hub.Clients.Client(connectionId).SendAsync("imageProgress", new
        {
            jobId,
            type = "failure",
            failure
        }, ct);

    public Task NotifyJobCompleteAsync(string connectionId, Guid jobId, JobStatus status, string message, CancellationToken ct) =>
        _hub.Clients.Client(connectionId).SendAsync("jobComplete", new
        {
            jobId,
            status,
            message
        }, ct);
}
