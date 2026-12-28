using System.Security.Cryptography;
using System.Text;

namespace LetsShop.Services.Catalog.Services.Names;

internal static class NameKeys
{
    /// <summary>The form of a name in which "Peak" and "peak " are the same, see <c>Brand.NameKey</c>.</summary>
    // Form C, because some systems write "é" as one character and others as an "e" with an accent behind it.
    public static string Of(string name) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(name.Trim().Normalize(NormalizationForm.FormC).ToLowerInvariant())));
}
