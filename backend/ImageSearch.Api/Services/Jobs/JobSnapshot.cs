using ImageSearch.Api.Models;

namespace ImageSearch.Api.Services;

/// <summary>Immutable fold of a job's event stream; safe to serialize directly.</summary>
public sealed record JobSnapshot(
    Guid JobId,
    string Query,
    JobState State,
    int? Total,                            // null until the search resolves
    IReadOnlyList<ImageResult> Images,     // successes so far, arrival order
    IReadOnlyList<ImageFailure> Failures,
    string? Message,                       // null until terminal
    DateTimeOffset CreatedAt,
    DateTimeOffset? FinishedAt);
