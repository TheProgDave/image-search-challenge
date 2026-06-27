namespace ImageSearch.Api.Models;

/// <summary>
/// A single image that failed to download, resize, or store. Carries enough for
/// the front end to surface a partial-success indicator without exposing
/// internal exception detail.
/// </summary>
public record ImageFailure(string Id, string Reason);
