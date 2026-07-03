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

        var result = controller.Search(new SearchRequest(null!));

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

        var result = controller.Search(new SearchRequest("cats"));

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

        var result = controller.Search(new SearchRequest("cats"));

        Assert.IsType<AcceptedAtRouteResult>(result);
    }

    [Fact]
    public void Search_WhenRateLimitNotExhausted_ReturnsAccepted()
    {
        var controller = BuildController(remaining: 5);

        var result = controller.Search(new SearchRequest("cats"));

        Assert.IsType<AcceptedAtRouteResult>(result);
    }

    // ── job start ─────────────────────────────────────────────────────────────

    [Fact]
    public void Search_WhenValid_StartsJobAndReturnsItsIdWithJobRoute()
    {
        var jobs = new StubSearchJobs();
        var controller = BuildController(remaining: null, jobs);

        var result = controller.Search(new SearchRequest("cats"));

        Assert.Equal("cats", jobs.LastQuery);
        var accepted = Assert.IsType<AcceptedAtRouteResult>(result);
        Assert.Equal("GetJob", accepted.RouteName);
        Assert.Equal(jobs.LastJobId, accepted.RouteValues!["id"]);
        var response = Assert.IsType<StartJobResponse>(accepted.Value);
        Assert.Equal(jobs.LastJobId, response.JobId);
    }

    [Fact]
    public void Search_WhenRateLimitExhausted_DoesNotStartAJob()
    {
        var jobs = new StubSearchJobs();
        var controller = BuildController(remaining: 0, jobs);

        controller.Search(new SearchRequest("cats"));

        Assert.Equal(0, jobs.StartCount);
    }

    // ── helpers ───────────────────────────────────────────────────────────────

    private static SearchController BuildController(int? remaining, ISearchJobs? jobs = null) =>
        new(jobs ?? new StubSearchJobs(), new StubTracker(remaining));

    private sealed class StubSearchJobs : ISearchJobs
    {
        public int StartCount { get; private set; }
        public Guid LastJobId { get; private set; }
        public string? LastQuery { get; private set; }

        public JobSnapshot Start(string query)
        {
            StartCount++;
            LastQuery = query;
            LastJobId = Guid.NewGuid();
            return new JobSnapshot(
                LastJobId, query, JobState.Running, null, [], [], null,
                DateTimeOffset.UnixEpoch, null);
        }

        public JobSnapshot? Find(Guid jobId) => null;
    }

    private sealed class StubTracker : IRateLimitTracker
    {
        public StubTracker(int? remaining) => Remaining = remaining;
        public int? Remaining { get; }
        public void Update(int remaining) { }
    }
}
