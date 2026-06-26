namespace ImageSearch.Api.Models;

/// <summary>
/// Envelope returned from the search endpoint. <see cref="Success"/> and
/// <see cref="Message"/> give the front end a consistent shape for both
/// success and error cases.
/// </summary>
public record SearchResponse(
    bool Success,
    string Message,
    IReadOnlyList<ImageResult> Images);
