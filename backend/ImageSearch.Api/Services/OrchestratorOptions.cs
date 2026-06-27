namespace ImageSearch.Api.Services;

/// <summary>
/// Tuning for the <see cref="ImageSearchOrchestrator"/>. Bound from the
/// <c>Processing</c> configuration section.
/// </summary>
public sealed class OrchestratorOptions
{
    /// <summary>
    /// Maximum number of images downloaded/resized/stored at once. Caps load on
    /// the network and CPU while keeping the pipeline well above sequential.
    /// </summary>
    public int MaxConcurrency { get; set; } = 3;
}
