using System.Net;
using ImageSearch.Api.Services;

namespace ImageSearch.Tests;

public class ImageDownloadServiceTests
{
    [Fact]
    public async Task DownloadAsync_ReturnsTheBytesServedAtTheUrl()
    {
        var expected = new byte[] { 1, 2, 3, 4, 5 };
        var service = CreateService(HttpStatusCode.OK, expected);

        var bytes = await service.DownloadAsync("https://img/original.jpg", CancellationToken.None);

        Assert.Equal(expected, bytes);
    }

    [Fact]
    public async Task DownloadAsync_WhenServerReturnsError_Throws()
    {
        var service = CreateService(HttpStatusCode.NotFound, []);

        await Assert.ThrowsAsync<HttpRequestException>(
            () => service.DownloadAsync("https://img/missing.jpg", CancellationToken.None));
    }

    private static ImageDownloadService CreateService(HttpStatusCode status, byte[] body)
    {
        var handler = new StubHandler(status, body);
        return new ImageDownloadService(new HttpClient(handler));
    }

    private sealed class StubHandler : HttpMessageHandler
    {
        private readonly HttpStatusCode _status;
        private readonly byte[] _body;

        public StubHandler(HttpStatusCode status, byte[] body)
        {
            _status = status;
            _body = body;
        }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(_status)
            {
                Content = new ByteArrayContent(_body),
            });
    }
}
