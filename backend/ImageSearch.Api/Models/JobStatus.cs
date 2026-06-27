namespace ImageSearch.Api.Models;

/// <summary>
/// Overall outcome of a search job, derived from the mix of per-image results.
/// <see cref="Completed"/> when every selected image processed successfully (or
/// there were no matches), <see cref="PartialSuccess"/> when some succeeded and
/// some failed, and <see cref="Failed"/> when the search itself failed or every
/// selected image failed.
/// </summary>
public enum JobStatus
{
    Completed,
    PartialSuccess,
    Failed,
}
