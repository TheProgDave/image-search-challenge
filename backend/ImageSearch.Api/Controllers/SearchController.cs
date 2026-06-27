using ImageSearch.Api.Models;
using ImageSearch.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace ImageSearch.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class SearchController : ControllerBase
{
    private readonly IServiceScopeFactory _scopeFactory;

    public SearchController(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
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
            return BadRequest(new { message = "Query and connectionId are required." });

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
