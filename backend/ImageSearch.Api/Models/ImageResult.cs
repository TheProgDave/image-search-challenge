namespace ImageSearch.Api.Models;

/// <summary>
/// A single processed image returned to the front end. URLs point at the
/// resized variants served by the back end (relative to the API origin).
/// </summary>
public record ImageResult(
    string Id,
    string ThumbnailUrl,
    string SmallUrl,
    string AuthorName,
    string AuthorProfileUrl,
    int Likes);
