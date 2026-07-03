using System.Text.Json.Serialization;
using ImageSearch.Api.Hubs;
using ImageSearch.Api.Services;
using Microsoft.Extensions.FileProviders;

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

// SignalR: pushes per-image progress and job-completion events to watchers of
// each job's group. JsonStringEnumConverter ensures JobState arrives as
// "Completed" not 0.
builder.Services.AddSignalR()
    .AddJsonProtocol(options =>
        options.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddUnsplashSearch();
builder.Services.AddImageProcessing();
builder.Services.AddSearchJobs();

var app = builder.Build();

if (app.Environment.IsDevelopment())
    app.MapOpenApi();

var storagePath = app.Services.GetRequiredService<ImageStorageOptions>().RootPath;
Directory.CreateDirectory(storagePath);
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(storagePath),
    RequestPath = ImageStore.RequestPath,
});

app.UseCors(FrontendCorsPolicy);
app.UseAuthorization();
app.MapControllers();
app.MapHub<ProgressHub>("/hubs/progress");

app.Run();
