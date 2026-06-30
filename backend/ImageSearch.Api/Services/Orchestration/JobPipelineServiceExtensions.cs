using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace ImageSearch.Api.Services;

public static class JobPipelineServiceExtensions
{
    public static IServiceCollection AddJobPipeline(this IServiceCollection services)
    {
        services.AddOptions<OrchestratorOptions>()
            .BindConfiguration("Processing")
            .ValidateOnStart();
        services.AddSingleton(sp => sp.GetRequiredService<IOptions<OrchestratorOptions>>().Value);

        services.AddSingleton<IJobNotifier, JobNotifier>();
        services.AddScoped<IImageSearchService, ImageSearchOrchestrator>();
        services.AddSingleton<IImageSearchDispatcher, ImageSearchDispatcher>();

        return services;
    }
}
