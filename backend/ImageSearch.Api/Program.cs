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

builder.Services.AddControllers();
builder.Services.AddOpenApi();

// Unsplash configuration (API key + base URL). The access key is supplied via
// configuration only; full secrets setup (User Secrets / env override) is
// issue 008. Bound once at startup and shared with the typed HttpClient client.
var unsplashOptions = builder.Configuration
    .GetSection("Unsplash")
    .Get<UnsplashOptions>() ?? new UnsplashOptions();
builder.Services.AddSingleton(unsplashOptions);

builder.Services.AddHttpClient<UnsplashSearchClient>();

// Real Unsplash-backed search: fetch results, select top 10 by likes, return
// metadata synchronously. Download/resize pipeline lands in a later slice.
builder.Services.AddScoped<IImageSearchService, ImageSearchOrchestrator>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseCors(FrontendCorsPolicy);

app.UseAuthorization();

app.MapControllers();

app.Run();
