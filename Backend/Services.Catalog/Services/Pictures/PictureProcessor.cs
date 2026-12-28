using LetsShop.Common;
using SkiaSharp;

namespace LetsShop.Services.Catalog.Services.Pictures;

internal sealed class PictureProcessor(PictureGate gate) : IPictureProcessor
{
    // An open picture takes four bytes for each pixel, whatever the size of its file. These are 32 MB.
    private const long MaxPixels = 8_000_000;

    // The longest side that WebP can have.
    private const int LongestSide = 16_383;

    // Good for photos: a higher number makes the files larger, and nobody sees a difference.
    private const float Quality = 82;

    private static readonly SKColorSpace srgb = SKColorSpace.CreateSrgb();

    // With the steps in between: a picture that shrinks to a tenth would otherwise flicker at fine lines.
    private static readonly SKSamplingOptions smooth = new(SKFilterMode.Linear, SKMipmapMode.Linear);

    public async Task<ProcessedPicture> ProcessAsync(Stream content, CancellationToken cancelToken)
    {
        // Only the beginning of the file. A small file can hold a picture that fills the memory, so its size is known before it is opened.
        using var stream = new SKManagedStream(content, disposeManagedStream: false);
        using var codec = SKCodec.Create(stream);
        if (codec is not { EncodedFormat: SKEncodedImageFormat.Jpeg or SKEncodedImageFormat.Png or SKEncodedImageFormat.Webp, FrameCount: <= 1 })
            throw Errors.PictureNotAPicture();
        if ((long)codec.Info.Width * codec.Info.Height > MaxPixels)
            throw Errors.PictureTooManyPixels();
        return await gate.RunAsync(() => convert(codec, cancelToken), cancelToken);
    }

    private static ProcessedPicture convert(SKCodec codec, CancellationToken cancelToken)
    {
        var info = codec.Info.WithColorType(SKColorType.Rgba8888).WithColorSpace(srgb);
        if (info.AlphaType != SKAlphaType.Opaque)
            info = info.WithAlphaType(SKAlphaType.Premul);
        using var pixels = new SKBitmap(info);
        // Also a file that ends too early is refused. Its lower part would be gray.
        if (codec.GetPixels(info, pixels.GetPixels()) != SKCodecResult.Success)
            throw Errors.PictureNotAPicture();
        pixels.SetImmutable(); // the image below can use them without a copy
        using var image = SKImage.FromBitmap(pixels);

        var files = new Dictionary<string, byte[]>();
        var size = SKSizeI.Empty;
        foreach (var width in PictureSizes.Widths) // the largest one comes last, and its size is the one to remember
        {
            cancelToken.ThrowIfCancellationRequested();
            (files[PictureSizes.FileOf(width)], size) = paint(image, codec.EncodedOrigin, width);
        }
        return new(files, size.Width, size.Height);
    }

    private static (byte[] File, SKSizeI Size) paint(SKImage image, SKEncodedOrigin origin, int maxWidth)
    {
        var turn = Upright.Turn(origin, image.Width, image.Height, out var upright);
        var scale = Math.Min(1, Math.Min(maxWidth / (double)upright.Width, LongestSide / (double)upright.Height));
        var size = new SKSizeI(Math.Max(1, (int)Math.Round(upright.Width * scale)), Math.Max(1, (int)Math.Round(upright.Height * scale)));

        // Without a color space the file gets no color profile, and every browser takes that for sRGB, which the pixels are.
        using var surface = SKSurface.Create(new SKImageInfo(size.Width, size.Height, SKColorType.Rgba8888, image.AlphaType))
            ?? throw new InvalidOperationException($"There is no room for a picture of {size.Width} x {size.Height} pixels.");
        surface.Canvas.Clear(SKColors.Transparent);
        // Each side on its own, because both were rounded. The picture then ends exactly at the edge.
        surface.Canvas.Scale(size.Width / (float)upright.Width, size.Height / (float)upright.Height);
        surface.Canvas.Concat(turn);
        surface.Canvas.DrawImage(image, 0, 0, smooth);

        using var painted = surface.PeekPixels();
        using var file = painted.Encode(new SKWebpEncoderOptions(SKWebpEncoderCompression.Lossy, Quality))
            ?? throw new InvalidOperationException($"A picture of {size.Width} x {size.Height} pixels could not be written as WebP.");
        return (file.ToArray(), size);
    }
}
