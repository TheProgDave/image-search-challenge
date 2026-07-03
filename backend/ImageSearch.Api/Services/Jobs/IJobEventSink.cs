namespace ImageSearch.Api.Services;

/// <summary>
/// Outbound delivery port. Addressed by JobId only — adapters decide who is
/// listening. Delivery is best-effort; implementations must not throw for
/// unreachable clients (publish failures are logged, never fail the job).
/// Events for one job arrive in Sequence order.
/// </summary>
public interface IJobEventSink
{
    ValueTask PublishAsync(JobEvent evt, CancellationToken ct);
}
