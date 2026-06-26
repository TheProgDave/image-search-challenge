namespace ImageSearch.Api.Models;

/// <summary>
/// The served URLs for a stored image's two variants, relative to the API
/// origin (e.g. "/images/{jobId}/{photoId}_small.jpg"). The front end resolves
/// these against the API base URL.
/// </summary>
public record StoredImageUrls(string SmallUrl, string ThumbnailUrl);
