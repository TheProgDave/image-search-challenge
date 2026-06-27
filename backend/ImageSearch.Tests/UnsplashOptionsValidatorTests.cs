using ImageSearch.Api.Services;

namespace ImageSearch.Tests;

public class UnsplashOptionsValidatorTests
{
    [Fact]
    public void EnsureValid_WithEmptyAccessKey_Throws()
    {
        var options = new UnsplashOptions { AccessKey = "" };
        Assert.Throws<InvalidOperationException>(() => UnsplashOptionsValidator.EnsureValid(options));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public void EnsureValid_WithNullOrWhitespaceAccessKey_Throws(string? key)
    {
        var options = new UnsplashOptions { AccessKey = key! };
        Assert.Throws<InvalidOperationException>(() => UnsplashOptionsValidator.EnsureValid(options));
    }

    [Fact]
    public void EnsureValid_WithValidAccessKey_DoesNotThrow()
    {
        var options = new UnsplashOptions { AccessKey = "test-key" };
        UnsplashOptionsValidator.EnsureValid(options);
    }

    [Fact]
    public void EnsureValid_ErrorMessage_MentionsUserSecretsAndEnvVar()
    {
        var options = new UnsplashOptions { AccessKey = "" };
        var ex = Assert.Throws<InvalidOperationException>(() => UnsplashOptionsValidator.EnsureValid(options));
        Assert.Contains("user-secrets", ex.Message);
        Assert.Contains("UNSPLASH__ACCESSKEY", ex.Message);
    }
}
