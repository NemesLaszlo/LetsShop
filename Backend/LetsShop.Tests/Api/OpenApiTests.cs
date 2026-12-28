using System.Text.Json;
using System.Text.Json.Nodes;
using LetsShop.Tests.Infrastructure;

namespace LetsShop.Tests.Api;

[Parallelizable(ParallelScope.All)]
public sealed class OpenApiTests
{
    private static readonly JsonSerializerOptions format = new() { WriteIndented = true, NewLine = "\n" };

    /// <summary>The frontend makes its types from the file, so a change of the API has to be a change of the file.</summary>
    [Test]
    public async Task The_file_describes_the_API()
    {
        await using var app = new TestApp { Environment = "Development" };
        var document = JsonNode.Parse(await app.CreateClient().GetStringAsync("/openapi/v1.json"))!;
        document.AsObject().Remove("servers"); // the address of this test
        // The compiler ends the lines of a comment as its system does.
        var current = document.ToJsonString(format).Replace(@"\r\n", @"\n") + "\n";
        var file = Path.Combine(TestFolders.Backend, "openapi.json");
        if (Environment.GetEnvironmentVariable("LETSSHOP_WRITE_OPENAPI") == "1")
            await File.WriteAllTextAsync(file, current);
        Assert.That((await File.ReadAllTextAsync(file)).ReplaceLineEndings("\n"), Is.EqualTo(current), "see \"The API\" in Backend/CLAUDE.md");
    }
}
