using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace ImageSearch.Api.Services;

public static class SearchJobServiceExtensions
{
    public static IServiceCollection AddSearchJobs(this IServiceCollection services)
    {
        services.AddOptions<JobOptions>()
            .BindConfiguration("Processing")
            .ValidateOnStart();
        services.AddSingleton(sp => sp.GetRequiredService<IOptions<JobOptions>>().Value);

        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<IJobEventSink, SignalRJobEventSink>();

        // One instance serves both roles: the job module and the hosted service
        // that drains it on shutdown.
        services.AddSingleton<SearchJobs>();
        services.AddSingleton<ISearchJobs>(sp => sp.GetRequiredService<SearchJobs>());
        services.AddHostedService(sp => sp.GetRequiredService<SearchJobs>());

        return services;
    }
}
