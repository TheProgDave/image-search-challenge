using System.Text.Json.Serialization;
using ImageSearch.Api.Hubs;
using ImageSearch.Api.Services;

var builder = WebApplication.CreateBuilder(args);

const string FrontendCorsPolicy = "AllowFrontend";

var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>() ?? ["http://localhost:5173"];

builder.Services.AddCors(options =>
{
    options.AddPolicy(FrontendCorsPolicy, policy => policy
        .WithOrigins(allowedOrigins)
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials());
});

builder.Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddOpenApi();

// SignalR: pushes per-image progress and job-completion events to the caller.
// JsonStringEnumConverter ensures JobStatus arrives as "Completed" not 0.
builder.Services.AddSignalR()
    .AddJsonProtocol(options =>
        options.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

var unsplashOptions = builder.Configuration
    .GetSection("Unsplash")
    .Get<UnsplashOptions>() ?? new UnsplashOptions();
UnsplashOptionsValidator.EnsureValid(unsplashOptions);
builder.Services.AddSingleton(unsplashOptions);

builder.Services.AddSingleton<IRateLimitTracker, RateLimitTracker>();
builder.Services.AddHttpClient<IUnsplashSearchClient, UnsplashSearchClient>();
builder.Services.AddHttpClient<IImageDownloadService, ImageDownloadService>();

var storageOptions = builder.Configuration
    .GetSection("Storage")
    .Get<ImageStorageOptions>() ?? new ImageStorageOptions();
storageOptions.RootPath = Path.Combine(builder.Environment.ContentRootPath, storageOptions.RootPath);
builder.Services.AddSingleton(storageOptions);
builder.Services.AddSingleton<IImageResizeService, ImageResizeService>();
builder.Services.AddSingleton<IImageStore, ImageStore>();

var orchestratorOptions = builder.Configuration
    .GetSection("Processing")
    .Get<OrchestratorOptions>() ?? new OrchestratorOptions();
builder.Services.AddSingleton(orchestratorOptions);

// IJobNotifier wraps the SignalR hub context — singleton because IHubContext is singleton.
builder.Services.AddSingleton<IJobNotifier, JobNotifier>();

builder.Services.AddScoped<IImageSearchService, ImageSearchOrchestrator>();
builder.Services.AddSingleton<IImageSearchDispatcher, ImageSearchDispatcher>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

var storagePath = storageOptions.RootPath;
Directory.CreateDirectory(storagePath);
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(storagePath),
    RequestPath = ImageStore.RequestPath,
});

app.UseCors(FrontendCorsPolicy);
app.UseAuthorization();
app.MapControllers();
app.MapHub<ProgressHub>("/hubs/progress");

app.Run();
