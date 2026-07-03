using ImageSearch.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace ImageSearch.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class JobsController : ControllerBase
{
    private readonly ISearchJobs _jobs;

    public JobsController(ISearchJobs jobs) => _jobs = jobs;

    /// <summary>
    /// Returns the current snapshot of a job — running or terminal — or 404 if
    /// the ID is unknown or the job has been evicted per the retention window.
    /// </summary>
    [HttpGet("{id:guid}", Name = "GetJob")]
    public IActionResult Get(Guid id) =>
        _jobs.Find(id) is { } snapshot ? Ok(snapshot) : NotFound();
}
