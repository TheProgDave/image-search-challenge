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
    /// Accepts a text query and returns the images to display. For now this
    /// returns placeholder data via <see cref="MockImageSearchService"/>.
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
                Images: []));
        }

        var response = await _searchService.SearchAsync(request.Query, cancellationToken);
        return Ok(response);
    }
}
