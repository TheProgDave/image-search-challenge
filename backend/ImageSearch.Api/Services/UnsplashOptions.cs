namespace ImageSearch.Api.Services;

/// <summary>
/// Configuration for talking to the Unsplash API. Bound from the "Unsplash"
/// configuration section. The access key is supplied via configuration only and
/// is never exposed to the front end (full secrets setup lands in issue 008).
/// </summary>
public sealed class UnsplashOptions
{
    public string AccessKey { get; set; } = string.Empty;

    public string BaseUrl { get; set; } = "https://api.unsplash.com";
}
