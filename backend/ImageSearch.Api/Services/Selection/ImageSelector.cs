using ImageSearch.Api.Models;

namespace ImageSearch.Api.Services;

/// <summary>
/// Pure selection of the images to display from a set of search results.
/// </summary>
public static class ImageSelector
{
    public static IReadOnlyList<UnsplashPhoto> SelectTop(
        IEnumerable<UnsplashPhoto> photos, int count = 10)
    {
        return photos
            .OrderByDescending(p => p.Likes)
            .Take(count)
            .ToList();
    }
}
