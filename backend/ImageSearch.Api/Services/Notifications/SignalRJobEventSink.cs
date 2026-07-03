using ImageSearch.Api.Hubs;
using Microsoft.AspNetCore.SignalR;

namespace ImageSearch.Api.Services;

/// <summary>
/// Maps typed job events onto the SignalR wire contract — the hub method names
/// and payload shapes the frontend listens for exist only here. Events are
/// addressed to the job's group, so whoever called <c>Watch(jobId)</c> hears
/// them; sends to an empty group are a no-op, never an error.
/// </summary>
public sealed class SignalRJobEventSink : IJobEventSink
{
    private readonly IHubContext<ProgressHub> _hub;

    public SignalRJobEventSink(IHubContext<ProgressHub> hub) => _hub = hub;

    public async ValueTask PublishAsync(JobEvent evt, CancellationToken ct)
    {
        var group = _hub.Clients.Group(ProgressHub.GroupName(evt.JobId));

        await (evt switch
        {
            JobStarted e => group.SendAsync("jobStarted",
                new { jobId = e.JobId, total = e.Total }, ct),
            ImageProcessed e => group.SendAsync("imageProgress",
                new { jobId = e.JobId, type = "success", result = e.Result }, ct),
            ImageFailed e => group.SendAsync("imageProgress",
                new { jobId = e.JobId, type = "failure", failure = e.Failure }, ct),
            JobCompleted e => group.SendAsync("jobComplete",
                new { jobId = e.JobId, status = e.State, message = e.Message }, ct),
            _ => Task.CompletedTask,
        });
    }
}
