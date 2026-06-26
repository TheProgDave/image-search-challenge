using System.Text.Json.Serialization;

namespace ImageSearch.Api.Models.Unsplash;

// DTOs mirroring the slice of Unsplash's search payload we consume. Internal to
// keep Unsplash's wire format an implementation detail of the search client; the
// rest of the app works with the normalised UnsplashPhoto record.

internal sealed record SearchResponseDto(
    [property: JsonPropertyName("results")] IReadOnlyList<PhotoDto>? Results);

internal sealed record PhotoDto(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("likes")] int Likes,
    [property: JsonPropertyName("urls")] UrlsDto? Urls,
    [property: JsonPropertyName("user")] UserDto? User);

internal sealed record UrlsDto(
    [property: JsonPropertyName("thumb")] string? Thumb,
    [property: JsonPropertyName("small")] string? Small,
    [property: JsonPropertyName("full")] string? Full);

internal sealed record UserDto(
    [property: JsonPropertyName("name")] string? Name,
    [property: JsonPropertyName("links")] UserLinksDto? Links);

internal sealed record UserLinksDto(
    [property: JsonPropertyName("html")] string? Html);
