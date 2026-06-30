namespace ImageSearch.Api.Services;

public interface IRateLimitTracker
{
    /// <summary>
    /// The last known remaining quota from Unsplash, or null if no search has
    /// completed yet.
    /// </summary>
    int? Remaining { get; }

    void Update(int remaining);
}
