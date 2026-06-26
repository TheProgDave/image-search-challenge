namespace ImageSearch.Api.Models;

/// <summary>
/// A single photo from an Unsplash search, normalised into the shape the rest
/// of the back end works with. Decoupled from Unsplash's raw JSON so changes to
/// their payload stay contained in the search client.
/// </summary>
public record UnsplashPhoto(
    string Id,
    int Likes,
    string AuthorName,
    string AuthorProfileUrl,
    string ThumbnailUrl,
    string SmallUrl,
    string SourceUrl);
