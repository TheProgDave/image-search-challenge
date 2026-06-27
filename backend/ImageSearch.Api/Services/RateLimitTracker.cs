namespace ImageSearch.Api.Services;

public sealed class RateLimitTracker : IRateLimitTracker
{
    private readonly object _lock = new();
    private int? _remaining;

    public int? Remaining { get { lock (_lock) return _remaining; } }

    public void Update(int remaining) { lock (_lock) _remaining = remaining; }
}
