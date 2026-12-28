using System.Globalization;

namespace LetsShop.Services.Catalog.Services.Pictures;

/// <summary>The sizes in which each picture is stored.</summary>
internal static class PictureSizes
{
    public const string ContentType = "image/webp";

    /// <summary>The widths in pixels: for a list, for the page of a product, and for a look at the details.</summary>
    public static IReadOnlyList<int> Widths { get; } = [320, 800, 1600];

    /// <summary>The name of a size in the folder of its picture.</summary>
    public static string FileOf(int width) => string.Create(CultureInfo.InvariantCulture, $"{width}.webp");
}
