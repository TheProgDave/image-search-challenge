using Microsoft.Extensions.Options;

namespace ImageSearch.Api.Services;

public sealed class UnsplashOptionsValidator : IValidateOptions<UnsplashOptions>
{
    private const string MissingKeyMessage =
        "Unsplash:AccessKey is not configured. " +
        "Local dev: dotnet user-secrets set \"Unsplash:AccessKey\" \"<your-key>\". " +
        "Other environments: set the UNSPLASH__ACCESSKEY environment variable.";

    public ValidateOptionsResult Validate(string? name, UnsplashOptions options) =>
        string.IsNullOrWhiteSpace(options.AccessKey)
            ? ValidateOptionsResult.Fail(MissingKeyMessage)
            : ValidateOptionsResult.Success;

    public static void EnsureValid(UnsplashOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.AccessKey))
            throw new InvalidOperationException(MissingKeyMessage);
    }
}
