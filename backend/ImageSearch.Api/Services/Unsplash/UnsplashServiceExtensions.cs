using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace ImageSearch.Api.Services;

public static class UnsplashServiceExtensions
{
    public static IServiceCollection AddUnsplashSearch(this IServiceCollection services)
    {
        services.AddSingleton<IValidateOptions<UnsplashOptions>, UnsplashOptionsValidator>();
        services.AddOptions<UnsplashOptions>()
            .BindConfiguration("Unsplash")
            .ValidateOnStart();
        services.AddSingleton(sp => sp.GetRequiredService<IOptions<UnsplashOptions>>().Value);

        services.AddSingleton<IRateLimitTracker, RateLimitTracker>();
        services.AddHttpClient<IUnsplashSearchClient, UnsplashSearchClient>();

        return services;
    }
}
