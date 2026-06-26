using ImageSearch.Api.Models;
using ImageSearch.Api.Services;

namespace ImageSearch.Tests;

public class ImageStoreTests
{
    [Fact]
    public async Task SaveAsync_WritesBothVariantsUnderPerJobFolderAndReturnsServedUrls()
    {
        var root = Path.Combine(Path.GetTempPath(), "imgstore-" + Guid.NewGuid());
        try
        {
            var store = new ImageStore(new ImageStorageOptions { RootPath = root });
            var jobId = Guid.NewGuid();
            var variants = new ResizedImages(Small: [1, 2], Thumbnail: [3, 4]);

            var urls = await store.SaveAsync(jobId, "abc123", variants, CancellationToken.None);

            Assert.Equal($"/images/{jobId}/abc123_small.jpg", urls.SmallUrl);
            Assert.Equal($"/images/{jobId}/abc123_thumb.jpg", urls.ThumbnailUrl);

            var jobFolder = Path.Combine(root, jobId.ToString());
            Assert.Equal(new byte[] { 1, 2 }, await File.ReadAllBytesAsync(
                Path.Combine(jobFolder, "abc123_small.jpg")));
            Assert.Equal(new byte[] { 3, 4 }, await File.ReadAllBytesAsync(
                Path.Combine(jobFolder, "abc123_thumb.jpg")));
        }
        finally
        {
            if (Directory.Exists(root))
            {
                Directory.Delete(root, recursive: true);
            }
        }
    }
}
