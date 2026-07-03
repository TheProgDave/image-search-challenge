using ImageSearch.Api.Models;

namespace ImageSearch.Api.Services;

/// <summary>Sequence is a per-job monotonic counter (1-based) — total order for delivery and replay.</summary>
public abstract record JobEvent(Guid JobId, int Sequence, DateTimeOffset At);

public sealed record JobStarted(Guid JobId, int Sequence, DateTimeOffset At, int Total)
    : JobEvent(JobId, Sequence, At);

public sealed record ImageProcessed(Guid JobId, int Sequence, DateTimeOffset At, ImageResult Result)
    : JobEvent(JobId, Sequence, At);

public sealed record ImageFailed(Guid JobId, int Sequence, DateTimeOffset At, ImageFailure Failure)
    : JobEvent(JobId, Sequence, At);

public sealed record JobCompleted(Guid JobId, int Sequence, DateTimeOffset At, JobState State, string Message)
    : JobEvent(JobId, Sequence, At);
