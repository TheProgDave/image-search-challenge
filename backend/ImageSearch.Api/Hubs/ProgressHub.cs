using Microsoft.AspNetCore.SignalR;

namespace ImageSearch.Api.Hubs;

/// <summary>
/// Carries live per-image progress to the front end. The skeleton only
/// establishes the hub; pushing progress events is wired up in a later slice.
/// </summary>
public sealed class ProgressHub : Hub
{
}
