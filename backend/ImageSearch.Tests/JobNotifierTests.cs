using ImageSearch.Api.Hubs;
using ImageSearch.Api.Models;
using ImageSearch.Api.Services;
using Microsoft.AspNetCore.SignalR;

namespace ImageSearch.Tests;

public class JobNotifierTests
{
    [Fact]
    public async Task NotifyJobStartedAsync_SendsJobStartedToCorrectConnection()
    {
        var (hub, sent) = BuildFakeHub();
        var notifier = new JobNotifier(hub);

        await notifier.NotifyJobStartedAsync("conn-D", Guid.Empty, 5, CancellationToken.None);

        var call = Assert.Single(sent);
        Assert.Equal("conn-D", call.ConnectionId);
        Assert.Equal("jobStarted", call.Method);
    }

    [Fact]
    public async Task NotifyImageProgressAsync_SendsImageProgressToCorrectConnection()
    {
        var (hub, sent) = BuildFakeHub();
        var notifier = new JobNotifier(hub);
        var result = new ImageResult("p1", "/thumb.jpg", "/small.jpg", "Alice", "https://unsplash.com/@alice", 10);

        await notifier.NotifyImageProgressAsync("conn-A", Guid.Empty, result, CancellationToken.None);

        var call = Assert.Single(sent);
        Assert.Equal("conn-A", call.ConnectionId);
        Assert.Equal("imageProgress", call.Method);
    }

    [Fact]
    public async Task NotifyImageFailureAsync_SendsImageProgressToCorrectConnection()
    {
        var (hub, sent) = BuildFakeHub();
        var notifier = new JobNotifier(hub);

        await notifier.NotifyImageFailureAsync("conn-B", Guid.Empty,
            new ImageFailure("p2", "timeout"), CancellationToken.None);

        var call = Assert.Single(sent);
        Assert.Equal("conn-B", call.ConnectionId);
        Assert.Equal("imageProgress", call.Method);
    }

    [Fact]
    public async Task NotifyJobCompleteAsync_SendsJobCompleteToCorrectConnection()
    {
        var (hub, sent) = BuildFakeHub();
        var notifier = new JobNotifier(hub);

        await notifier.NotifyJobCompleteAsync("conn-C", Guid.Empty,
            JobStatus.Completed, "Done", CancellationToken.None);

        var call = Assert.Single(sent);
        Assert.Equal("conn-C", call.ConnectionId);
        Assert.Equal("jobComplete", call.Method);
    }

    // ── helpers ───────────────────────────────────────────────────────────────

    private static (IHubContext<ProgressHub>, List<SentCall>) BuildFakeHub()
    {
        var sent = new List<SentCall>();
        return (new FakeHubContext(sent), sent);
    }

    public record SentCall(string ConnectionId, string Method, object?[] Args);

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

        public IClientProxy Client(string connectionId) => new RecordingProxy(connectionId, _sent);

        public IClientProxy All => throw new NotImplementedException();
        public IClientProxy AllExcept(IReadOnlyList<string> excludedConnectionIds) => throw new NotImplementedException();
        public IClientProxy Clients(IReadOnlyList<string> connectionIds) => throw new NotImplementedException();
        public IClientProxy Group(string groupName) => throw new NotImplementedException();
        public IClientProxy GroupExcept(string groupName, IReadOnlyList<string> excludedConnectionIds) => throw new NotImplementedException();
        public IClientProxy Groups(IReadOnlyList<string> groupNames) => throw new NotImplementedException();
        public IClientProxy User(string userId) => throw new NotImplementedException();
        public IClientProxy Users(IReadOnlyList<string> userIds) => throw new NotImplementedException();
    }

    private sealed class RecordingProxy : IClientProxy
    {
        private readonly string _connectionId;
        private readonly List<SentCall> _sent;

        public RecordingProxy(string connectionId, List<SentCall> sent)
        {
            _connectionId = connectionId;
            _sent = sent;
        }

        public Task SendCoreAsync(string method, object?[] args, CancellationToken cancellationToken = default)
        {
            _sent.Add(new(_connectionId, method, args));
            return Task.CompletedTask;
        }
    }
}
