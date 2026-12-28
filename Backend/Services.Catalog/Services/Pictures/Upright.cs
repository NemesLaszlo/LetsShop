using SkiaSharp;

namespace LetsShop.Services.Catalog.Services.Pictures;

/// <summary>Cameras store a picture as the sensor saw it, and write next to it how it has to be turned.</summary>
internal static class Upright
{
    /// <summary>How to paint a picture so that it stands upright.</summary>
    /// <param name="origin">Where the first pixel of the file belongs, and in which direction the lines go.</param>
    /// <param name="width">The width in the file.</param>
    /// <param name="height">The height in the file.</param>
    /// <param name="size">The size after the turn.</param>
    public static SKMatrix Turn(SKEncodedOrigin origin, int width, int height, out SKSizeI size)
    {
        // In the last four, the lines of the file are the columns of the picture.
        size = origin >= SKEncodedOrigin.LeftTop ? new(height, width) : new(width, height);
        var (w, h) = (size.Width, size.Height);
        return origin switch
        {
            SKEncodedOrigin.TopRight => matrix(-1, 0, w, 0, 1, 0),
            SKEncodedOrigin.BottomRight => matrix(-1, 0, w, 0, -1, h),
            SKEncodedOrigin.BottomLeft => matrix(1, 0, 0, 0, -1, h),
            SKEncodedOrigin.LeftTop => matrix(0, 1, 0, 1, 0, 0),
            SKEncodedOrigin.RightTop => matrix(0, -1, w, 1, 0, 0),
            SKEncodedOrigin.RightBottom => matrix(0, -1, w, -1, 0, h),
            SKEncodedOrigin.LeftBottom => matrix(0, 1, 0, -1, 0, h),
            _ => SKMatrix.Identity
        };
    }

    // The new x is a * x + b * y + c, the new y is d * x + e * y + f.
    private static SKMatrix matrix(float a, float b, float c, float d, float e, float f) => new(a, b, c, d, e, f, 0, 0, 1);
}
