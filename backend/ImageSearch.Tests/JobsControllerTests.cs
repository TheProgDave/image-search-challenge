using ImageSearch.Api.Controllers;
using ImageSearch.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace ImageSearch.Tests;

public class JobsControllerTests
{
    [Fact]
    public void Get_WhenTheJobExists_ReturnsItsSnapshot()
    {
        var snapshot = new JobSnapshot(
            Guid.NewGuid(), "cats", JobState.Completed, 3, [], [], "Done",
            DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch.AddSeconds(5));
        var controller = new JobsController(new StubSearchJobs(snapshot));

        var result = controller.Get(snapshot.JobId);

        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.Same(snapshot, ok.Value);
    }

    [Fact]
    public void Get_WhenTheJobIsUnknownOrEvicted_Returns404()
    {
        var controller = new JobsController(new StubSearchJobs(snapshot: null));

        var result = controller.Get(Guid.NewGuid());

        Assert.IsType<NotFoundResult>(result);
    }

    private sealed class StubSearchJobs : ISearchJobs
    {
        private readonly JobSnapshot? _snapshot;
        public StubSearchJobs(JobSnapshot? snapshot) => _snapshot = snapshot;

        public JobSnapshot Start(string query) => throw new NotImplementedException();
        public JobSnapshot? Find(Guid jobId) => _snapshot;
    }
}
