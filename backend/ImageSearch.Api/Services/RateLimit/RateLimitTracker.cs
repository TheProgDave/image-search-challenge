namespace ImageSearch.Api.Services;

public sealed class RateLimitTracker : IRateLimitTracker
{
    // Unsplash resets its quota on a rolling 1-hour window.
    private static readonly TimeSpan ResetWindow = TimeSpan.FromHours(1);

    private readonly TimeProvider _time;
    private readonly object _lock = new();
    private int _remaining = -1;       // -1 = not yet observed
    private DateTimeOffset _zeroedAt;

    public RateLimitTracker() : this(TimeProvider.System) { }
    public RateLimitTracker(TimeProvider time) => _time = time;

    public int? Remaining
    {
        get
        {
            lock (_lock)
            {
                if (_remaining < 0) return null;
                // If the quota has been at zero for a full reset window, treat it as
                // unknown again so the next request is allowed through to probe Unsplash.
                if (_remaining == 0 && _time.GetUtcNow() - _zeroedAt >= ResetWindow)
                {
                    _remaining = -1;
                    return null;
                }
                return _remaining;
            }
        }
    }

    public void Update(int remaining)
    {
        var clamped = Math.Max(0, remaining);
        lock (_lock)
        {
            // Monotone-decreasing: never raise the count, so a stale slow-arriving
            // response from a concurrent search cannot undo a fresher lower value.
            if (_remaining < 0 || clamped < _remaining)
            {
                // Record when the quota first reaches zero so we can expire it.
                if (clamped == 0 && _remaining != 0)
                    _zeroedAt = _time.GetUtcNow();
                _remaining = clamped;
            }
        }
    }
}
