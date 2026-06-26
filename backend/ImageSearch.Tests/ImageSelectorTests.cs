using ImageSearch.Api.Models;
using ImageSearch.Api.Services;

namespace ImageSearch.Tests;

public class ImageSelectorTests
{
    private static UnsplashPhoto Photo(string id, int likes) =>
        new(id, likes, "Author", "https://unsplash.com/@author",
            $"https://img/{id}/thumb", $"https://img/{id}/small", $"https://img/{id}/full");

    [Fact]
    public void SelectTop_ReturnsTenMostLikedInDescendingOrder()
    {
        // 12 photos with distinct like counts 5..16, deliberately unsorted.
        var photos = new[] { 11, 5, 16, 8, 14, 6, 12, 9, 15, 7, 13, 10 }
            .Select(likes => Photo($"p{likes}", likes))
            .ToList();

        var selected = ImageSelector.SelectTop(photos);

        Assert.Equal(10, selected.Count);
        Assert.Equal(
            new[] { 16, 15, 14, 13, 12, 11, 10, 9, 8, 7 },
            selected.Select(p => p.Likes));
    }

    [Fact]
    public void SelectTop_WithFewerThanTen_ReturnsAllSortedByLikes()
    {
        var photos = new[] { 3, 9, 1 }
            .Select(likes => Photo($"p{likes}", likes))
            .ToList();

        var selected = ImageSelector.SelectTop(photos);

        Assert.Equal(new[] { 9, 3, 1 }, selected.Select(p => p.Likes));
    }

    [Fact]
    public void SelectTop_WithNoResults_ReturnsEmptyListWithoutError()
    {
        var selected = ImageSelector.SelectTop([]);

        Assert.Empty(selected);
    }

    [Fact]
    public void SelectTop_WithTiedLikes_PreservesInputOrderDeterministically()
    {
        // Three photos share the top like count; the runner-up sorts below them.
        var photos = new[]
        {
            Photo("first", 50),
            Photo("second", 50),
            Photo("low", 10),
            Photo("third", 50),
        };

        var selected = ImageSelector.SelectTop(photos);

        Assert.Equal(
            new[] { "first", "second", "third", "low" },
            selected.Select(p => p.Id));
    }
}
