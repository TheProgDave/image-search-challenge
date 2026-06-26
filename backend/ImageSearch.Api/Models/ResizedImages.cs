namespace ImageSearch.Api.Models;

/// <summary>
/// The two resized JPEG variants produced for a single source image: a 1024px
/// longest-edge <see cref="Small"/> and a 256px longest-edge <see cref="Thumbnail"/>.
/// </summary>
public record ResizedImages(byte[] Small, byte[] Thumbnail);
