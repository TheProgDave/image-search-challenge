namespace ImageSearch.Api.Services;

/// <summary>
/// Owns the full lifecycle of image-search jobs: creation, background
/// execution, observable state, progress publication, and retention.
/// Start returns immediately; all work happens in the background.
/// Snapshots remain queryable after completion (and after client
/// disconnect) until evicted per the configured retention window.
/// Thread-safe singleton.
/// </summary>
public interface ISearchJobs
{
    /// <summary>
    /// Registers a new job and schedules it for background execution.
    /// The returned snapshot's JobId is immediately resolvable via Find.
    /// Never throws for pipeline failures — those surface as job state.
    /// </summary>
    JobSnapshot Start(string query);

    /// <summary>Point-in-time snapshot of a job, or null if unknown or evicted.</summary>
    JobSnapshot? Find(Guid jobId);
}
