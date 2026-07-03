namespace ImageSearch.Api.Services;

/// <summary>
/// Tuning for <see cref="SearchJobs"/>. Bound from the <c>Processing</c>
/// configuration section.
/// </summary>
public sealed class JobOptions
{
    /// <summary>
    /// Maximum number of images downloaded/resized/stored at once. Caps load on
    /// the network and CPU while keeping the pipeline well above sequential.
    /// </summary>
    public int MaxConcurrency { get; set; } = 3;

    /// <summary>
    /// How long a terminal job's snapshot stays queryable via Find before it is
    /// evicted from the in-memory store.
    /// </summary>
    public TimeSpan Retention { get; set; } = TimeSpan.FromMinutes(30);
}
