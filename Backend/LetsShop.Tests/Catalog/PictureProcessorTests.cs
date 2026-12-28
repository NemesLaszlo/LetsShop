using System.Text;
using CommonLibraries;
using LetsShop.Common;
using LetsShop.Services.Catalog.Services.Pictures;
using NUnit.Framework.Constraints;
using SkiaSharp;

namespace LetsShop.Tests.Catalog;

[Parallelizable(ParallelScope.All)]
public class PictureProcessorTests
{
    [TestCase(2000, 1000, "320x160 800x400 1600x800")]
    [TestCase(1000, 500, "320x160 800x400 1000x500", TestName = "A picture never becomes larger")]
    [TestCase(100, 50, "100x50 100x50 100x50")]
    [TestCase(1, 1, "1x1 1x1 1x1")]
    [TestCase(3000, 1, "320x1 800x1 1600x1")]
    [TestCase(300, 20000, "246x16383 246x16383 246x16383", TestName = "WebP has a longest side")]
    public async Task There_are_three_sizes(int width, int height, string expected)
    {
        var picture = await processAsync(TestPictures.Png(width, height));
        Assert.That(picture.Files.Keys, Is.EqualTo(new[] { "320.webp", "800.webp", "1600.webp" }));
        var sizes = picture.Files.Values.Select(sizeOf).ToArray();
        Assert.That(string.Join(' ', sizes.Select(s => $"{s.Width}x{s.Height}")), Is.EqualTo(expected));
        Assert.That((picture.Width, picture.Height), Is.EqualTo((sizes[2].Width, sizes[2].Height)));
    }

    [Test]
    public async Task A_picture_of_a_phone_stands_upright_and_tells_nothing([Range(1, 8)] int orientation)
    {
        var file = TestPictures.FromPhone(orientation, 1200, 600);
        Assert.That(Encoding.Latin1.GetString(file), Does.Contain("Exif").And.Contain(TestPictures.Secret), "the test itself");
        var picture = await processAsync(file);
        Assert.That((picture.Width, picture.Height), Is.EqualTo((1200, 600)));
        foreach (var (name, webP) in picture.Files)
        {
            Assert.That(TestPictures.PartsOf(webP), Is.EqualTo(new[] { "VP8 " }), name);
            Assert.That(Encoding.Latin1.GetString(webP), Does.Not.Contain("Exif").And.Not.Contain(TestPictures.Secret), name);
            assertCorners(webP, name);
        }
    }

    [Test]
    public async Task All_three_formats_are_taken()
    {
        foreach (var file in new[] { TestPictures.Jpeg(400, 200), TestPictures.Png(400, 200), TestPictures.WebP(400, 200) })
            assertCorners((await processAsync(file)).Files["320.webp"], "");
    }

    [Test]
    public async Task What_is_transparent_stays_so()
    {
        foreach (var webP in (await processAsync(TestPictures.Transparent(1000))).Files.Values)
        {
            using var picture = SKBitmap.Decode(webP);
            Assert.That(picture.GetPixel(0, 0).Alpha, Is.Zero);
            assertColor(picture.GetPixel(picture.Width / 2, picture.Height / 2), SKColors.Lime, "");
        }
    }

    [Test]
    public async Task A_color_looks_the_same_afterwards()
    {
        var color = new SKColor(200, 60, 40);
        var file = TestPictures.WideColors(color);
        using (var codec = SKCodec.Create(new SKMemoryStream(file)))
            Assert.That(codec.Info.ColorSpace.IsSrgb, Is.False, "the test itself");
        var webP = (await processAsync(file)).Files["320.webp"];
        Assert.That(TestPictures.PartsOf(webP), Is.EqualTo(new[] { "VP8 " }), "no profile");
        using var picture = SKBitmap.Decode(webP);
        assertColor(picture.GetPixel(50, 50), color, "");
    }

    [Test]
    public void What_is_no_picture_is_refused()
    {
        var jpeg = TestPictures.Jpeg(400, 200);
        using (var codec = SKCodec.Create(new SKMemoryStream(TestPictures.Animated())))
            Assert.That(codec.FrameCount, Is.EqualTo(2), "the test itself");
        // One of the smallest GIF files. The format is fine for a browser, but not one of ours.
        var gif = Convert.FromBase64String("R0lGODlhAQABAIAAAAAAAP///yH5BAEAAAAALAAAAAABAAEAAAIBRAA7");
        Assert.Multiple(() =>
        {
            refused([], ErrorCode.PictureNotAPicture);
            refused("Not a picture"u8.ToArray(), ErrorCode.PictureNotAPicture);
            refused("<script>alert(1)</script>"u8.ToArray(), ErrorCode.PictureNotAPicture);
            refused("<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"9\" height=\"9\"/>"u8.ToArray(), ErrorCode.PictureNotAPicture);
            refused(gif, ErrorCode.PictureNotAPicture);
            refused(TestPictures.Animated(), ErrorCode.PictureNotAPicture);
            refused(jpeg[..100], ErrorCode.PictureNotAPicture);
            refused(jpeg[..(jpeg.Length / 2)], ErrorCode.PictureNotAPicture);
        });
    }

    [Test]
    public void Too_many_pixels_are_refused_before_the_file_is_opened()
    {
        Assert.Multiple(() =>
        {
            refused(TestPictures.Promising(10_000, 5_000), ErrorCode.PictureTooManyPixels); // opened, it would be no picture
            refused(TestPictures.Promising(4_001, 2_000), ErrorCode.PictureTooManyPixels);
            refused(TestPictures.Promising(65_536, 65_536), ErrorCode.PictureTooManyPixels); // as an int, their product is 0
            refused(TestPictures.Promising(4_000, 2_000), ErrorCode.PictureNotAPicture); // exactly as many as allowed, so it is opened
        });
    }

    [Test]
    public async Task Two_are_open_and_six_wait()
    {
        using var gate = new PictureGate();
        using var end = new ManualResetEventSlim();
        var (open, most) = (0, 0);
        var works = Enumerable.Range(0, 8).Select(i => gate.RunAsync(() =>
        {
            most = Math.Max(most, Interlocked.Increment(ref open));
            end.Wait();
            Interlocked.Decrement(ref open);
            return i;
        }, CancellationToken.None)).ToArray();
        Assert.That(() => gate.RunAsync(() => 0, CancellationToken.None), throws(ErrorCode.PictureBusy));
        Assert.That(() => Volatile.Read(ref open), Is.EqualTo(2).After(10_000, 10));
        end.Set();
        Assert.That(await Task.WhenAll(works), Is.EqualTo(Enumerable.Range(0, 8)));
        Assert.That(most, Is.EqualTo(2));
        Assert.That(await gate.RunAsync(() => 9, CancellationToken.None), Is.EqualTo(9), "all places are free again");
    }

    [Test]
    public async Task Nobody_waits_forever_and_work_that_fails_leaves_its_place()
    {
        using var gate = new PictureGate { LongestWait = TimeSpan.FromMilliseconds(50) };
        using var end = new ManualResetEventSlim();
        var works = Enumerable.Range(0, 2).Select(_ => gate.RunAsync<int>(() =>
        {
            end.Wait();
            throw Errors.PictureNotAPicture();
        }, CancellationToken.None)).ToArray();
        Assert.That(() => gate.RunAsync(() => 0, CancellationToken.None), throws(ErrorCode.PictureBusy));
        using var gone = new CancellationTokenSource(10);
        Assert.That(() => gate.RunAsync(() => 0, gone.Token), Throws.InstanceOf<OperationCanceledException>());
        end.Set();
        foreach (var work in works)
            Assert.That(() => work, throws(ErrorCode.PictureNotAPicture));
        Assert.That(await Task.WhenAll(Enumerable.Range(0, 2).Select(i => gate.RunAsync(() => i, CancellationToken.None))), Is.EqualTo(new[] { 0, 1 }));
    }

    private static async Task<ProcessedPicture> processAsync(byte[] file)
    {
        using var gate = new PictureGate();
        using var content = new MemoryStream(file);
        var picture = await new PictureProcessor(gate).ProcessAsync(content, CancellationToken.None);
        Assert.That(content.CanRead, "the stream belongs to the caller");
        return picture;
    }

    private static void refused(byte[] file, ErrorCode code) => Assert.That(() => processAsync(file), throws(code));

    private static EqualConstraint<ErrorCode> throws(ErrorCode code) =>
        Throws.TypeOf<AppException<ErrorCode>>().With.Property(nameof(AppException<ErrorCode>.Error)).EqualTo(code);

    private static SKSizeI sizeOf(byte[] webP)
    {
        using var codec = SKCodec.Create(new SKMemoryStream(webP));
        Assert.That(codec.EncodedFormat, Is.EqualTo(SKEncodedImageFormat.Webp));
        return codec.Info.Size;
    }

    private static void assertCorners(byte[] webP, string name)
    {
        using var picture = SKBitmap.Decode(webP);
        var (right, bottom) = (picture.Width - 1, picture.Height - 1);
        foreach (var (index, (x, y)) in new[] { (0, 0), (right, 0), (0, bottom), (right, bottom) }.Index())
            assertColor(picture.GetPixel(x, y), TestPictures.Corners[index], $"{name}, corner {index}");
    }

    // The formats lose a little of a color.
    private static void assertColor(SKColor color, SKColor expected, string what)
    {
        Assert.That(color.Alpha, Is.EqualTo(255), what);
        foreach (var (part, wanted) in new[] { (color.Red, expected.Red), (color.Green, expected.Green), (color.Blue, expected.Blue) })
            Assert.That((int)part, Is.EqualTo(wanted).Within(12), $"{what}: {color} in place of {expected}");
    }
}
