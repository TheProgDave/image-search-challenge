namespace ImageSearch.Api.Services;

public static class UnsplashOptionsValidator
{
    public static void EnsureValid(UnsplashOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.AccessKey))
            throw new InvalidOperationException(
                "Unsplash:AccessKey is not configured. " +
                "Local dev: dotnet user-secrets set \"Unsplash:AccessKey\" \"<your-key>\". " +
                "Other environments: set the UNSPLASH__ACCESSKEY environment variable.");
    }
}
