using Microsoft.Extensions.DependencyInjection;

namespace ImageSearch.Api.Services;

public sealed class ImageSearchDispatcher : IImageSearchDispatcher
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ImageSearchDispatcher> _logger;

    public ImageSearchDispatcher(IServiceScopeFactory scopeFactory, ILogger<ImageSearchDispatcher> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    public Guid Dispatch(string query, string connectionId)
    {
        var jobId = Guid.NewGuid();

        _ = Task.Run(async () =>
        {
            try
            {
                await using var scope = _scopeFactory.CreateAsyncScope();
                var service = scope.ServiceProvider.GetRequiredService<IImageSearchService>();
                await service.RunAsync(jobId, query, connectionId, CancellationToken.None);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Unhandled failure in background job {JobId} for query {Query}", jobId, query);
            }
        });

        return jobId;
    }
}
