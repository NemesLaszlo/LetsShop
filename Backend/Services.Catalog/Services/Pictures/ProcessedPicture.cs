namespace LetsShop.Services.Catalog.Services.Pictures;

/// <summary>A picture that can be stored.</summary>
/// <param name="Files">A WebP file for each of the <see cref="PictureSizes"/>, by its name. None is wider than the picture that came in.</param>
/// <param name="Width">The width of the largest one in pixels.</param>
/// <param name="Height">The height of the largest one in pixels.</param>
public sealed record ProcessedPicture(IReadOnlyDictionary<string, byte[]> Files, int Width, int Height);
