namespace ImageSearch.Api.Services;

public sealed class RateLimitTracker : IRateLimitTracker
{
    private readonly object _lock = new();
    private int _remaining = -1;  // -1 = not yet observed

    // Volatile.Read gives acquire semantics without taking the lock on the hot read path.
    public int? Remaining
    {
        get
        {
            var r = Volatile.Read(ref _remaining);
            return r < 0 ? null : r;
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
                _remaining = clamped;
        }
    }
}
