using ImageSearch.Api.Services;
using Microsoft.AspNetCore.SignalR;

namespace ImageSearch.Api.Hubs;

public sealed class ProgressHub : Hub
{
    private readonly ISearchJobs _jobs;

    public ProgressHub(ISearchJobs jobs) => _jobs = jobs;

    /// <summary>SignalR group that receives a job's events.</summary>
    public static string GroupName(Guid jobId) => $"job:{jobId:N}";

    /// <summary>
    /// Joins this connection to the job's event group, THEN returns the
    /// snapshot — the caller may see overlap (an image in both snapshot and a
    /// subsequent event) but never a gap. Clients dedupe by image id.
    /// </summary>
    public async Task<JobSnapshot?> Watch(Guid jobId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, GroupName(jobId));
        return _jobs.Find(jobId);
    }
}
