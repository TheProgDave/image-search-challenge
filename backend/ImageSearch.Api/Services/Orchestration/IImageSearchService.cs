using ImageSearch.Api.Models;

namespace ImageSearch.Api.Services;

public interface IImageSearchService
{
    Task RunAsync(Guid jobId, string query, string connectionId, CancellationToken cancellationToken);
}
