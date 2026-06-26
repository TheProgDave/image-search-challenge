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

// Skeleton search service returning placeholder data; replaced by the real
// Unsplash-backed pipeline in a later slice.
builder.Services.AddScoped<IImageSearchService, MockImageSearchService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseCors(FrontendCorsPolicy);

app.UseAuthorization();

app.MapControllers();

app.Run();
