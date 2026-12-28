using LetsShop.Common.Services.Mail;

namespace LetsShop.Services.Email.Services.Texts;

/// <summary>Makes links to the pages of the shop.</summary>
/// <param name="publicUrl">
/// <c>HttpSettings:PublicUrl</c>. Never the address of a request: whoever sends the request chooses that one, and could so put a link to a
/// page of their own into a mail of the shop.
/// </param>
internal sealed class MailLinks(string publicUrl)
{
    private readonly string _start = asBrowsersWrite(new Uri(publicUrl)).TrimEnd('/');

    /// <param name="path">A path of <see cref="Links"/>.</param>
    public string To(string path) => _start + path;

    // Without accents in the host, because some mail programs end a link at the first one.
    private static string asBrowsersWrite(Uri address) => new UriBuilder(address) { Host = address.IdnHost }.Uri.AbsoluteUri;
}
