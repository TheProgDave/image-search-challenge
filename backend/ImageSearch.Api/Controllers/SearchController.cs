using ImageSearch.Api.Models;
using ImageSearch.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace ImageSearch.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class SearchController : ControllerBase
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IRateLimitTracker _rateLimitTracker;

    public SearchController(IServiceScopeFactory scopeFactory, IRateLimitTracker rateLimitTracker)
    {
        _scopeFactory = scopeFactory;
        _rateLimitTracker = rateLimitTracker;
    }

    /// <summary>
    /// Accepts a search query and SignalR connection ID, fires the pipeline in
    /// the background, and returns a job ID immediately. Progress and completion
    /// events are pushed directly to the caller via the SignalR hub.
    /// </summary>
    [HttpPost]
    public IActionResult Search([FromBody] SearchRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(new { success = false, message = "Query and connectionId are required." });

        if (_rateLimitTracker.Remaining == 0)
            return StatusCode(StatusCodes.Status429TooManyRequests,
                new { success = false, message = "Unsplash rate limit reached. Please try again later." });

        var jobId = Guid.NewGuid();

        _ = Task.Run(async () =>
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<IImageSearchService>();
            await service.RunAsync(jobId, request.Query, request.ConnectionId, CancellationToken.None);
        });

        return Accepted(new StartJobResponse(jobId));
    }
}
