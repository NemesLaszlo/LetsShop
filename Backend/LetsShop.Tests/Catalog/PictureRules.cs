using System.Net;
using System.Net.Http.Headers;
using LetsShop.Database;
using LetsShop.Services.Catalog.Models.Products.DTOs;
using LetsShop.Services.FileStorage.Services;
using LetsShop.Tests.Harness;
using LetsShop.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SkiaSharp;

namespace LetsShop.Tests.Catalog;

/// <summary>What has to hold for pictures in every store. The folder is tested here, others in Live/.</summary>
public static class PictureRules
{
    public static async Task CheckAsync(TestApp app)
    {
        var catalog = new TestCatalog(app);
        var product = await catalog.AddProductAsync();
        var first = (await catalog.AddPictureAsync(product.Id, TestPictures.FromPhone(6, 900, 600))).PictureIds.Single();
        var ids = (await catalog.AddPictureAsync(product.Id, TestPictures.Png(100, 50))).PictureIds;
        Assert.That(ids, Has.Count.EqualTo(2));
        Assert.That(ids[0], Is.EqualTo(first), "a new one comes last");

        foreach (var (size, width) in new[] { (320, 320), (800, 800), (1600, 900) })
        {
            var answer = await catalog.Visitor.GetAsync($"/api/pictures/{first}/{size}");
            Assert.That(answer.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(answer.Content.Headers.ContentType!.ToString(), Is.EqualTo("image/webp"));
            Assert.That(answer.Headers.NonValidated["Cache-Control"].ToString(), Is.EqualTo("public, max-age=31536000, immutable"));
            var file = await answer.Content.ReadAsByteArrayAsync();
            Assert.That(answer.Content.Headers.ContentLength, Is.EqualTo(file.Length));
            Assert.That(TestPictures.PartsOf(file), Is.EqualTo(new[] { "VP8 " }), "nothing but the picture");
            using var picture = SKBitmap.Decode(file);
            Assert.That(picture.Width, Is.EqualTo(width));
            var again = new HttpRequestMessage(HttpMethod.Get, $"/api/pictures/{first}/{size}") { Headers = { IfNoneMatch = { new EntityTagHeaderValue(answer.Headers.ETag!.Tag) } } };
            Assert.That((await catalog.Visitor.SendAsync(again)).StatusCode, Is.EqualTo(HttpStatusCode.NotModified));
        }
        foreach (var path in new[] { $"{first}/640", $"{Guid.NewGuid()}/320" })
        {
            var missing = await catalog.Visitor.GetAsync($"/api/pictures/{path}");
            Assert.That(await ApiCalls.OutcomeAsync(missing), Is.EqualTo("404 PictureNotFound"));
            Assert.That(missing.Headers.NonValidated.Contains("Cache-Control") ? missing.Headers.NonValidated["Cache-Control"].ToString() : "",
                Does.Not.Contain("public"));
        }

        var order = $"/api/admin/products/{product.Id}/pictures/order";
        foreach (var wrong in new Guid[][] { [], [ids[0]], [ids[0], ids[0]], [ids[0], Guid.NewGuid()], [.. ids, Guid.NewGuid()] })
            Assert.That(await catalog.Admin.TryAsync(HttpMethod.Put, order, new { pictureIds = wrong }), Is.EqualTo("400 InvalidInput"));
        var turned = await catalog.Admin.CallAsync<AdminProductDTO>(HttpMethod.Put, order, new { pictureIds = ids.Reverse() });
        Assert.That(turned.PictureIds, Is.EqualTo(ids.Reverse()));

        await using var scope = app.Services.CreateAsyncScope();
        var folder = await scope.ServiceProvider.GetRequiredService<AppDb>().ProductPictures.Where(p => p.Id == first).Select(p => p.FileKey).SingleAsync();
        var files = app.Services.GetRequiredService<IFileStore>();
        await using (var kept = (await files.OpenAsync($"{folder}/320.webp", CancellationToken.None))!.Content)
            Assert.That(kept.ReadByte(), Is.EqualTo('R'));
        var rest = await catalog.Admin.CallAsync<AdminProductDTO>(HttpMethod.Delete, $"/api/admin/pictures/{first}");
        Assert.That(rest.PictureIds, Is.EqualTo(new[] { ids[1] }));
        Assert.That(await catalog.Admin.TryAsync(HttpMethod.Delete, $"/api/admin/pictures/{first}"), Is.EqualTo("404 PictureNotFound"));
        Assert.That(await catalog.Visitor.TryAsync(HttpMethod.Get, $"/api/pictures/{first}/320"), Is.EqualTo("404 PictureNotFound"));
        Assert.That(await files.OpenAsync($"{folder}/320.webp", CancellationToken.None), Is.Null, "the files are gone too");
        Assert.That(await catalog.Visitor.TryAsync(HttpMethod.Get, $"/api/pictures/{ids[1]}/320"), Is.EqualTo("200"));
    }
}
