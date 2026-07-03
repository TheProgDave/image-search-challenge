using ImageSearch.Api.Models;
using ImageSearch.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace ImageSearch.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class SearchController : ControllerBase
{
    private readonly ISearchJobs _jobs;
    private readonly IRateLimitTracker _rateLimitTracker;

    public SearchController(ISearchJobs jobs, IRateLimitTracker rateLimitTracker)
    {
        _jobs = jobs;
        _rateLimitTracker = rateLimitTracker;
    }

    /// <summary>
    /// Accepts a search query, starts the job in the background, and returns
    /// its ID immediately. Progress arrives via the SignalR hub's job group
    /// (join with <c>watch(jobId)</c>); the snapshot is at GET /api/jobs/{id}.
    /// </summary>
    [HttpPost]
    public IActionResult Search([FromBody] SearchRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(new { success = false, message = "A search query is required." });

        if (_rateLimitTracker.Remaining == 0)
            return StatusCode(StatusCodes.Status429TooManyRequests,
                new { success = false, message = "Unsplash rate limit reached. Please try again later." });

        var job = _jobs.Start(request.Query);
        return AcceptedAtRoute("GetJob", new { id = job.JobId }, new StartJobResponse(job.JobId));
    }
}
