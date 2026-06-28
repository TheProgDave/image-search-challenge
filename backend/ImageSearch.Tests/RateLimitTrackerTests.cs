using ImageSearch.Api.Services;

namespace ImageSearch.Tests;

public class RateLimitTrackerTests
{
    [Fact]
    public void Remaining_BeforeAnyUpdate_IsNull()
    {
        var tracker = new RateLimitTracker();
        Assert.Null(tracker.Remaining);
    }

    [Fact]
    public void Update_SetsRemainingOnFirstCall()
    {
        var tracker = new RateLimitTracker();
        tracker.Update(42);
        Assert.Equal(42, tracker.Remaining);
    }

    [Fact]
    public void Update_WithLowerValue_DecreasesRemaining()
    {
        var tracker = new RateLimitTracker();
        tracker.Update(10);
        tracker.Update(5);
        Assert.Equal(5, tracker.Remaining);
    }

    [Fact]
    public void Update_WithHigherValueAfterLower_DoesNotRaiseRemaining()
    {
        var tracker = new RateLimitTracker();
        tracker.Update(5);
        tracker.Update(10);
        Assert.Equal(5, tracker.Remaining);
    }

    [Fact]
    public void Update_WithNegativeValue_ClampsToZero()
    {
        var tracker = new RateLimitTracker();
        tracker.Update(-1);
        Assert.Equal(0, tracker.Remaining);
    }

    // ── quota expiry ──────────────────────────────────────────────────────────

    [Fact]
    public void Remaining_WhenZeroAndWindowNotElapsed_ReturnsZero()
    {
        var time = new FakeTimeProvider();
        var tracker = new RateLimitTracker(time);
        tracker.Update(0);
        time.Advance(TimeSpan.FromMinutes(59));
        Assert.Equal(0, tracker.Remaining);
    }

    [Fact]
    public void Remaining_WhenZeroAndWindowElapsed_ReturnsNull()
    {
        var time = new FakeTimeProvider();
        var tracker = new RateLimitTracker(time);
        tracker.Update(0);
        time.Advance(TimeSpan.FromHours(1));
        Assert.Null(tracker.Remaining);
    }

    [Fact]
    public void Remaining_AfterWindowExpiry_AcceptsNewUpdate()
    {
        var time = new FakeTimeProvider();
        var tracker = new RateLimitTracker(time);
        tracker.Update(0);
        time.Advance(TimeSpan.FromHours(1));
        _ = tracker.Remaining; // triggers reset to unknown
        tracker.Update(25);
        Assert.Equal(25, tracker.Remaining);
    }

    // ── helpers ───────────────────────────────────────────────────────────────

    private sealed class FakeTimeProvider : TimeProvider
    {
        private DateTimeOffset _now = DateTimeOffset.UtcNow;
        public void Advance(TimeSpan delta) => _now += delta;
        public override DateTimeOffset GetUtcNow() => _now;
    }
}
