using ImageSearch.Api.Services;

namespace ImageSearch.Tests;

public class ResizeCalculatorTests
{
    [Fact]
    public void Fit_Landscape_ScalesWidthToTargetAndPreservesAspectRatio()
    {
        var (width, height) = ResizeCalculator.Fit(2000, 1000, longestEdge: 1024);

        Assert.Equal(1024, width);
        Assert.Equal(512, height);
    }

    [Fact]
    public void Fit_Portrait_ScalesHeightToTargetAndPreservesAspectRatio()
    {
        var (width, height) = ResizeCalculator.Fit(1000, 2000, longestEdge: 1024);

        Assert.Equal(512, width);
        Assert.Equal(1024, height);
    }

    [Fact]
    public void Fit_Square_ScalesBothEdgesToTarget()
    {
        var (width, height) = ResizeCalculator.Fit(800, 800, longestEdge: 256);

        Assert.Equal(256, width);
        Assert.Equal(256, height);
    }

    [Fact]
    public void Fit_SourceSmallerThanTarget_UpscalesToTarget()
    {
        // Per design decision: always scale the longest edge to the target,
        // even when that means upscaling a smaller source.
        var (width, height) = ResizeCalculator.Fit(500, 250, longestEdge: 1024);

        Assert.Equal(1024, width);
        Assert.Equal(512, height);
    }
}
