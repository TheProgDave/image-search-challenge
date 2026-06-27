using ImageSearch.Api.Models;
using ImageSearch.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace ImageSearch.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class SearchController : ControllerBase
{
    private readonly IImageSearchService _searchService;

    public SearchController(IImageSearchService searchService)
    {
        _searchService = searchService;
    }

    /// <summary>
    /// Accepts a text query and returns the processed images to display,
    /// with URLs pointing at the resized variants served by this API.
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<SearchResponse>> Search(
        [FromBody] SearchRequest request,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(new SearchResponse(
                Success: false,
                Message: "A search query is required.",
                Status: JobStatus.Failed,
                Images: [],
                Failures: []));
        }

        var response = await _searchService.SearchAsync(request.Query, cancellationToken);
        return Ok(response);
    }
}
