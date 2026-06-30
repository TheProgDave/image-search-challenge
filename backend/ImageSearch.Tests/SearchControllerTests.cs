using System.Text.Json;
using ImageSearch.Api.Controllers;
using ImageSearch.Api.Models;
using ImageSearch.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace ImageSearch.Tests;

public class SearchControllerTests
{
    // ── model validation ─────────────────────────────────────────────────────

    [Fact]
    public void Search_WhenModelStateInvalid_Returns400WithSuccessFalseEnvelope()
    {
        var controller = BuildController(remaining: null);
        controller.ModelState.AddModelError("Query", "A search query is required.");

        var result = controller.Search(new SearchRequest(null!, null!));

        var bad = Assert.IsType<BadRequestObjectResult>(result);
        var json = JsonSerializer.Serialize(bad.Value);
        using var doc = JsonDocument.Parse(json);
        Assert.False(doc.RootElement.GetProperty("success").GetBoolean());
        Assert.False(string.IsNullOrEmpty(doc.RootElement.GetProperty("message").GetString()));
    }

    // ── rate-limit guard ──────────────────────────────────────────────────────

    [Fact]
    public void Search_WhenRateLimitExhausted_Returns429WithEnvelope()
    {
        var controller = BuildController(remaining: 0);

        var result = controller.Search(new SearchRequest("cats", "conn-1"));

        var status = Assert.IsType<ObjectResult>(result);
        Assert.Equal(429, status.StatusCode);
        var json = JsonSerializer.Serialize(status.Value);
        using var doc = JsonDocument.Parse(json);
        Assert.False(doc.RootElement.GetProperty("success").GetBoolean());
        Assert.False(string.IsNullOrEmpty(doc.RootElement.GetProperty("message").GetString()));
    }

    [Fact]
    public void Search_WhenRateLimitUnknown_ReturnsAccepted()
    {
        var controller = BuildController(remaining: null);

        var result = controller.Search(new SearchRequest("cats", "conn-1"));

        Assert.IsType<AcceptedResult>(result);
    }

    [Fact]
    public void Search_WhenRateLimitNotExhausted_ReturnsAccepted()
    {
        var controller = BuildController(remaining: 5);

        var result = controller.Search(new SearchRequest("cats", "conn-1"));

        Assert.IsType<AcceptedResult>(result);
    }

    // ── dispatch ──────────────────────────────────────────────────────────────

    [Fact]
    public void Search_WhenValid_DispatchesWithCorrectArgsAndReturnsJobId()
    {
        var dispatcher = new StubDispatcher();
        var controller = BuildController(remaining: null, dispatcher);

        var result = controller.Search(new SearchRequest("cats", "conn-1"));

        Assert.Equal("cats", dispatcher.LastQuery);
        Assert.Equal("conn-1", dispatcher.LastConnectionId);
        var accepted = Assert.IsType<AcceptedResult>(result);
        var response = Assert.IsType<StartJobResponse>(accepted.Value);
        Assert.Equal(dispatcher.LastJobId, response.JobId);
    }

    [Fact]
    public void Search_WhenRateLimitExhausted_DoesNotDispatch()
    {
        var dispatcher = new StubDispatcher();
        var controller = BuildController(remaining: 0, dispatcher);

        controller.Search(new SearchRequest("cats", "conn-1"));

        Assert.Equal(0, dispatcher.DispatchCount);
    }

    // ── helpers ───────────────────────────────────────────────────────────────

    private static SearchController BuildController(int? remaining, IImageSearchDispatcher? dispatcher = null) =>
        new(dispatcher ?? new StubDispatcher(), new StubTracker(remaining));

    private sealed class StubDispatcher : IImageSearchDispatcher
    {
        public int DispatchCount { get; private set; }
        public Guid LastJobId { get; private set; }
        public string? LastQuery { get; private set; }
        public string? LastConnectionId { get; private set; }

        public Guid Dispatch(string query, string connectionId)
        {
            DispatchCount++;
            LastQuery = query;
            LastConnectionId = connectionId;
            LastJobId = Guid.NewGuid();
            return LastJobId;
        }
    }

    private sealed class StubTracker : IRateLimitTracker
    {
        public StubTracker(int? remaining) => Remaining = remaining;
        public int? Remaining { get; }
        public void Update(int remaining) { }
    }
}
