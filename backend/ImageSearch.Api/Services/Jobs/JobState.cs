namespace ImageSearch.Api.Services;

/// <summary>
/// Lifecycle state of an image-search job. <see cref="Running"/> until the
/// module commits the single terminal event: <see cref="Completed"/> when every
/// selected image processed successfully (or there were no matches),
/// <see cref="PartialSuccess"/> when some succeeded and some failed,
/// <see cref="Failed"/> when the search itself failed or every selected image
/// failed, and <see cref="Cancelled"/> when shutdown stopped the job mid-flight.
/// </summary>
public enum JobState
{
    Running,
    Completed,
    PartialSuccess,
    Failed,
    Cancelled,
}
