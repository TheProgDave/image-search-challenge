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
}
