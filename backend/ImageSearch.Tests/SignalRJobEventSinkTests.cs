using ImageSearch.Api.Hubs;
using ImageSearch.Api.Models;
using ImageSearch.Api.Services;
using Microsoft.AspNetCore.SignalR;

namespace ImageSearch.Tests;

/// <summary>
/// Mapping tests for the one file that owns the SignalR wire contract: typed
/// event in → correct hub method name, payload, and job group out.
/// </summary>
public class SignalRJobEventSinkTests
{
    private static readonly Guid JobId = Guid.Parse("00000000-0000-0000-0000-000000000001");
    private static readonly DateTimeOffset At = DateTimeOffset.UnixEpoch;

    [Fact]
    public async Task PublishAsync_JobStarted_SendsJobStartedToTheJobGroup()
    {
        var (sink, sent) = BuildSink();

        await sink.PublishAsync(new JobStarted(JobId, 1, At, Total: 5), CancellationToken.None);

        var call = Assert.Single(sent);
        Assert.Equal(ProgressHub.GroupName(JobId), call.Group);
        Assert.Equal("jobStarted", call.Method);
    }

    [Fact]
    public async Task PublishAsync_ImageProcessed_SendsImageProgressToTheJobGroup()
    {
        var (sink, sent) = BuildSink();
        var result = new ImageResult("p1", "/thumb.jpg", "/small.jpg", "Alice", "https://unsplash.com/@alice", 10);

        await sink.PublishAsync(new ImageProcessed(JobId, 2, At, result), CancellationToken.None);

        var call = Assert.Single(sent);
        Assert.Equal(ProgressHub.GroupName(JobId), call.Group);
        Assert.Equal("imageProgress", call.Method);
    }

    [Fact]
    public async Task PublishAsync_ImageFailed_SendsImageProgressToTheJobGroup()
    {
        var (sink, sent) = BuildSink();

        await sink.PublishAsync(
            new ImageFailed(JobId, 2, At, new ImageFailure("p2", "timeout")), CancellationToken.None);

        var call = Assert.Single(sent);
        Assert.Equal(ProgressHub.GroupName(JobId), call.Group);
        Assert.Equal("imageProgress", call.Method);
    }

    [Fact]
    public async Task PublishAsync_JobCompleted_SendsJobCompleteToTheJobGroup()
    {
        var (sink, sent) = BuildSink();

        await sink.PublishAsync(
            new JobCompleted(JobId, 3, At, JobState.Completed, "Done"), CancellationToken.None);

        var call = Assert.Single(sent);
        Assert.Equal(ProgressHub.GroupName(JobId), call.Group);
        Assert.Equal("jobComplete", call.Method);
    }

    // ── helpers ───────────────────────────────────────────────────────────────

    private static (SignalRJobEventSink, List<SentCall>) BuildSink()
    {
        var sent = new List<SentCall>();
        return (new SignalRJobEventSink(new FakeHubContext(sent)), sent);
    }

    public record SentCall(string Group, string Method, object?[] Args);

    private sealed class FakeHubContext : IHubContext<ProgressHub>
    {
        private readonly List<SentCall> _sent;
        public FakeHubContext(List<SentCall> sent) => _sent = sent;

        public IHubClients Clients => new FakeHubClients(_sent);
        public IGroupManager Groups => throw new NotImplementedException();
    }

    private sealed class FakeHubClients : IHubClients
    {
        private readonly List<SentCall> _sent;
        public FakeHubClients(List<SentCall> sent) => _sent = sent;

        public IClientProxy Group(string groupName) => new RecordingProxy(groupName, _sent);

        public IClientProxy All => throw new NotImplementedException();
        public IClientProxy AllExcept(IReadOnlyList<string> excludedConnectionIds) => throw new NotImplementedException();
        public IClientProxy Client(string connectionId) => throw new NotImplementedException();
        public IClientProxy Clients(IReadOnlyList<string> connectionIds) => throw new NotImplementedException();
        public IClientProxy GroupExcept(string groupName, IReadOnlyList<string> excludedConnectionIds) => throw new NotImplementedException();
        public IClientProxy Groups(IReadOnlyList<string> groupNames) => throw new NotImplementedException();
        public IClientProxy User(string userId) => throw new NotImplementedException();
        public IClientProxy Users(IReadOnlyList<string> userIds) => throw new NotImplementedException();
    }

    private sealed class RecordingProxy : IClientProxy
    {
        private readonly string _group;
        private readonly List<SentCall> _sent;

        public RecordingProxy(string group, List<SentCall> sent)
        {
            _group = group;
            _sent = sent;
        }

        public Task SendCoreAsync(string method, object?[] args, CancellationToken cancellationToken = default)
        {
            _sent.Add(new(_group, method, args));
            return Task.CompletedTask;
        }
    }
}
