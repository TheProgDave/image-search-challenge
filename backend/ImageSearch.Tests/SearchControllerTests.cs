using System.Text.Json;
using ImageSearch.Api.Controllers;
using ImageSearch.Api.Models;
using ImageSearch.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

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

    // ── helpers ───────────────────────────────────────────────────────────────

    private static SearchController BuildController(int? remaining) =>
        new(new NullScopeFactory(), new StubTracker(remaining));

    private sealed class StubTracker : IRateLimitTracker
    {
        public StubTracker(int? remaining) => Remaining = remaining;
        public int? Remaining { get; }
        public void Update(int remaining) { }
    }

    // The fire-and-forget Task.Run in the controller discards exceptions, so
    // CreateScope throwing is fine — the controller has already returned Accepted.
    private sealed class NullScopeFactory : IServiceScopeFactory
    {
        public IServiceScope CreateScope() => throw new NotSupportedException();
    }
}
