using System.Text.Json.Serialization;
using ImageSearch.Api.Services;

var builder = WebApplication.CreateBuilder(args);

const string FrontendCorsPolicy = "AllowFrontend";

// Origins of the front-end dev server allowed to call the API. Configurable so
// the port can change without a recompile; defaults to the Vite dev server.
var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>() ?? ["http://localhost:5173"];

builder.Services.AddCors(options =>
{
    options.AddPolicy(FrontendCorsPolicy, policy => policy
        .WithOrigins(allowedOrigins)
        .AllowAnyHeader()
        .AllowAnyMethod()
        // Credentials are required for the SignalR WebSocket handshake added
        // in a later slice.
        .AllowCredentials());
});

// Serialize enums (e.g. JobStatus) as strings so the front end works with
// "PartialSuccess" rather than a magic number.
builder.Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddOpenApi();

// Unsplash configuration (API key + base URL). The access key is supplied via
// configuration only; full secrets setup (User Secrets / env override) is
// issue 008. Bound once at startup and shared with the typed HttpClient client.
var unsplashOptions = builder.Configuration
    .GetSection("Unsplash")
    .Get<UnsplashOptions>() ?? new UnsplashOptions();
builder.Services.AddSingleton(unsplashOptions);

builder.Services.AddHttpClient<IUnsplashSearchClient, UnsplashSearchClient>();
builder.Services.AddHttpClient<IImageDownloadService, ImageDownloadService>();

// Where processed images are written and served from. Relative paths resolve
// against the app's content root.
var storageOptions = builder.Configuration
    .GetSection("Storage")
    .Get<ImageStorageOptions>() ?? new ImageStorageOptions();
storageOptions.RootPath = Path.Combine(builder.Environment.ContentRootPath, storageOptions.RootPath);
builder.Services.AddSingleton(storageOptions);
builder.Services.AddSingleton<IImageResizeService, ImageResizeService>();
builder.Services.AddSingleton<IImageStore, ImageStore>();

// Bounded-concurrency + error-isolation tuning for the orchestrator.
var orchestratorOptions = builder.Configuration
    .GetSection("Processing")
    .Get<OrchestratorOptions>() ?? new OrchestratorOptions();
builder.Services.AddSingleton(orchestratorOptions);

// Real Unsplash-backed search: fetch results, select top 10 by likes, download
// + resize each under a bounded-concurrency fan-out with per-image error
// isolation, and return served image URLs plus an overall job status.
builder.Services.AddScoped<IImageSearchService, ImageSearchOrchestrator>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// Serve processed images from the storage folder. The directory must exist
// before the middleware is wired up.
Directory.CreateDirectory(storageOptions.RootPath);
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(storageOptions.RootPath),
    RequestPath = ImageStore.RequestPath,
});

app.UseCors(FrontendCorsPolicy);

app.UseAuthorization();

app.MapControllers();

app.Run();
