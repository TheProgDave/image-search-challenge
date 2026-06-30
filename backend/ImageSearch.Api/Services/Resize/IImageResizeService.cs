using ImageSearch.Api.Models;

namespace ImageSearch.Api.Services;

/// <summary>
/// Produces the resized variants for a downloaded image. Extracted as an
/// interface so the orchestrator can be tested with a fake resizer, keeping the
/// real SkiaSharp decode/encode out of orchestration tests.
/// </summary>
public interface IImageResizeService
{
    ResizedImages Resize(byte[] original);
}
