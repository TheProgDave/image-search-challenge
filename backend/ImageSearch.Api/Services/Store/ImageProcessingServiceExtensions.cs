using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace ImageSearch.Api.Services;

public static class ImageProcessingServiceExtensions
{
    public static IServiceCollection AddImageProcessing(this IServiceCollection services)
    {
        services.AddOptions<ImageStorageOptions>()
            .BindConfiguration("Storage")
            .ValidateOnStart();
        services.AddSingleton(sp =>
        {
            var opts = sp.GetRequiredService<IOptions<ImageStorageOptions>>().Value;
            var env = sp.GetRequiredService<IHostEnvironment>();
            opts.RootPath = Path.Combine(env.ContentRootPath, opts.RootPath);
            return opts;
        });

        services.AddHttpClient<IImageDownloadService, ImageDownloadService>();
        services.AddSingleton<IImageResizeService, ImageResizeService>();
        services.AddSingleton<IImageStore, ImageStore>();

        return services;
    }
}
