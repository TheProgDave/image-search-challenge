namespace ImageSearch.Api.Services;

/// <summary>
/// Configuration for where processed images are written on local disk. Bound
/// from the "Storage" configuration section. The folder is served to the front
/// end via static file middleware at <see cref="ImageStore.RequestPath"/>.
/// </summary>
public sealed class ImageStorageOptions
{
    public string RootPath { get; set; } = "storage";
}
