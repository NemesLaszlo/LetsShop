using System.Buffers.Binary;
using System.Text;
using SkiaSharp;

namespace LetsShop.Tests.Catalog;

/// <summary>Pictures for uploads. Each corner of them has a color of its own, so a test sees how they were turned.</summary>
internal static class TestPictures
{
    /// <summary>In the order top left, top right, bottom left, bottom right.</summary>
    public static readonly SKColor[] Corners = [SKColors.Red, SKColors.Lime, SKColors.Blue, SKColors.Yellow];

    public const string Secret = "a secret place";

    public static byte[] Jpeg(int width, int height) => encode(draw(width, height), SKEncodedImageFormat.Jpeg);

    public static byte[] Png(int width, int height) => encode(draw(width, height), SKEncodedImageFormat.Png);

    public static byte[] WebP(int width, int height) => encode(draw(width, height), SKEncodedImageFormat.Webp);

    /// <summary>Green in the middle and nothing around it.</summary>
    public static byte[] Transparent(int size)
    {
        using var picture = new SKBitmap(size, size, SKColorType.Rgba8888, SKAlphaType.Premul);
        picture.Erase(SKColors.Transparent);
        using (var canvas = new SKCanvas(picture))
        using (var paint = new SKPaint { Color = SKColors.Lime })
            canvas.DrawRect(size / 4f, size / 4f, size / 2f, size / 2f, paint);
        return encode(picture, SKEncodedImageFormat.Png);
    }

    /// <summary>One color, written with the color profile of a new phone, in which the same color has other numbers.</summary>
    public static byte[] WideColors(SKColor color)
    {
        using var space = SKColorSpace.CreateRgb(SKColorSpaceTransferFn.Srgb, SKColorSpaceXyz.DisplayP3);
        using var picture = new SKBitmap(new SKImageInfo(100, 100, SKColorType.Rgba8888, SKAlphaType.Opaque, space));
        using (var canvas = new SKCanvas(picture))
            canvas.Clear(color);
        return encode(picture, SKEncodedImageFormat.Png);
    }

    /// <summary>A picture as a phone stores it: with the way it has to be turned, a place and a text.</summary>
    /// <param name="orientation">1 to 8, as Exif numbers them.</param>
    /// <param name="width">The width after it was turned.</param>
    /// <param name="height">The height after it was turned.</param>
    public static byte[] FromPhone(int orientation, int width, int height)
    {
        using var upright = draw(width, height);
        // From the definition of Exif: where in the upright picture the pixel (x, y) of the file belongs.
        Func<int, int, (int X, int Y)> placeOf = orientation switch
        {
            1 => (x, y) => (x, y),
            2 => (x, y) => (width - 1 - x, y),
            3 => (x, y) => (width - 1 - x, height - 1 - y),
            4 => (x, y) => (x, height - 1 - y),
            5 => (x, y) => (y, x),
            6 => (x, y) => (width - 1 - y, x),
            7 => (x, y) => (width - 1 - y, height - 1 - x),
            _ => (x, y) => (y, height - 1 - x)
        };
        var (fileWidth, fileHeight) = orientation > 4 ? (height, width) : (width, height);
        using var stored = new SKBitmap(fileWidth, fileHeight, SKColorType.Rgba8888, SKAlphaType.Opaque);
        for (var y = 0; y < fileHeight; y++)
            for (var x = 0; x < fileWidth; x++)
            {
                var (toX, toY) = placeOf(x, y);
                stored.SetPixel(x, y, upright.GetPixel(toX, toY));
            }
        var jpeg = encode(stored, SKEncodedImageFormat.Jpeg);
        var exif = exifOf(orientation);
        byte[] length = [(byte)((exif.Length + 2) >> 8), (byte)(exif.Length + 2)];
        return [.. jpeg[..2], 0xFF, 0xE1, .. length, .. exif, .. jpeg[2..]];
    }

    /// <summary>A small PNG whose header promises another size. Whoever opens it finds almost nothing.</summary>
    public static byte[] Promising(int width, int height)
    {
        var png = Png(8, 8);
        BinaryPrimitives.WriteInt32BigEndian(png.AsSpan(16), width);
        BinaryPrimitives.WriteInt32BigEndian(png.AsSpan(20), height);
        BinaryPrimitives.WriteUInt32BigEndian(png.AsSpan(29), crcOf(png.AsSpan(12, 17)));
        return png;
    }

    /// <summary>A WebP file with the same small picture twice, one after the other.</summary>
    public static byte[] Animated()
    {
        const int side = 16;
        var picture = WebP(side, side)[12..]; // the part behind "RIFF", the length and "WEBP"
        byte[] size = [side - 1, 0, 0, side - 1, 0, 0];
        byte[] frame = [0, 0, 0, 0, 0, 0, .. size, 100, 0, 0, 0, .. picture];
        byte[] parts =
        [
            .. part("VP8X", [2, 0, 0, 0, .. size]), .. part("ANIM", [0, 0, 0, 0, 0, 0]), .. part("ANMF", frame), .. part("ANMF", frame)
        ];
        return part("RIFF", [.. "WEBP"u8, .. parts]);

        static byte[] part(string name, byte[] content)
        {
            var length = new byte[4];
            BinaryPrimitives.WriteInt32LittleEndian(length, content.Length);
            return [.. Encoding.ASCII.GetBytes(name), .. length, .. content];
        }
    }

    /// <summary>The names of the parts of a WebP file. A profile would be "ICCP", and data of the camera "EXIF".</summary>
    public static List<string> PartsOf(byte[] webP)
    {
        Assert.That(Encoding.ASCII.GetString(webP, 0, 4) + Encoding.ASCII.GetString(webP, 8, 4), Is.EqualTo("RIFFWEBP"));
        var parts = new List<string>();
        for (var at = 12; at < webP.Length;)
        {
            parts.Add(Encoding.ASCII.GetString(webP, at, 4));
            var length = BinaryPrimitives.ReadInt32LittleEndian(webP.AsSpan(at + 4));
            at += 8 + length + length % 2;
        }
        return parts;
    }

    private static SKBitmap draw(int width, int height)
    {
        var picture = new SKBitmap(width, height, SKColorType.Rgba8888, SKAlphaType.Opaque);
        using var canvas = new SKCanvas(picture);
        foreach (var (index, color) in Corners.Index())
        {
            using var paint = new SKPaint { Color = color };
            canvas.DrawRect(index % 2 * width / 2, index / 2 * height / 2, width, height, paint);
        }
        return picture;
    }

    private static byte[] encode(SKBitmap picture, SKEncodedImageFormat format)
    {
        using var data = picture.Encode(format, 95);
        return data.ToArray();
    }

    private static byte[] exifOf(int orientation)
    {
        var text = Encoding.ASCII.GetBytes($"{Secret}\0\0"); // 16 bytes
        using var bytes = new MemoryStream();
        using var to = new BinaryWriter(bytes);
        to.Write("Exif\0\0II*\0"u8);
        to.Write(8); // the first table follows. All places count from the "II"
        to.Write((short)3);
        entry(0x010E, 2, text.Length, 50); // a description, behind this table
        entry(0x0112, 3, 1, orientation);
        entry(0x8825, 4, 1, 66); // the table with the place
        to.Write(0);
        to.Write(text);
        to.Write((short)1);
        entry(0x0001, 2, 2, 'N'); // north
        to.Write(0);
        return bytes.ToArray();

        void entry(int tag, short type, int count, int value)
        {
            to.Write((ushort)tag);
            to.Write(type);
            to.Write(count);
            to.Write(value);
        }
    }

    private static uint crcOf(ReadOnlySpan<byte> bytes)
    {
        var crc = uint.MaxValue;
        foreach (var one in bytes)
        {
            crc ^= one;
            for (var bit = 0; bit < 8; bit++)
                crc = (crc & 1) == 1 ? (crc >> 1) ^ 0xEDB88320 : crc >> 1;
        }
        return ~crc;
    }
}
