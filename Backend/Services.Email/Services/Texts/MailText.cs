using System.Net;
using LetsShop.Services.Email.Models;

namespace LetsShop.Services.Email.Services.Texts;

/// <summary>
/// Writes a mail once and gives it back as text and as simple HTML, so the two cannot say different things. It encodes all texts for the
/// HTML.
/// </summary>
internal sealed class MailText
{
    // Styles at each element and no pictures: many mail programs drop everything else, and load nothing from outside.
    private const string Font = "font-family:-apple-system,'Segoe UI',Roboto,Helvetica,Arial,sans-serif;font-size:16px;line-height:1.5";
    private const string Quiet = "color:#667085;font-size:14px";
    private const string Line = "border-top:1px solid #d0d5dd";

    // One entry for each block. An empty line stands between two blocks of the text.
    private readonly List<string> _text = [];
    private readonly List<string> _html = [];

    /// <summary>A few sentences.</summary>
    public MailText Paragraph(string text) => add($"{text}\n", $"<p style=\"margin:0 0 16px\">{encode(text)}</p>\n");

    /// <summary>A title with lines below it, such as an address.</summary>
    public MailText Lines(string title, IReadOnlyCollection<string> lines) => add(
        $"{title}:\n{string.Join('\n', lines)}\n",
        $"<p style=\"margin:0 0 16px\"><span style=\"{Quiet}\">{encode(title)}</span><br>{string.Join("<br>", lines.Select(encode))}</p>\n");

    /// <summary>What was bought and what it costs. The last row is the sum.</summary>
    public MailText Amounts(IReadOnlyCollection<(string Name, string Amount)> rows) => add(
        string.Concat(rows.Select(row => $"{row.Name}: {row.Amount}\n")),
        $"""
        <table role="presentation" style="width:100%;border-collapse:collapse;margin:0 0 16px">
        {string.Concat(rows.Select((row, i) => rowOf(row.Name, row.Amount, isSum: i == rows.Count - 1)))}</table>

        """);

    /// <summary>The page to go on with.</summary>
    public MailText Link(string label, string url) => add(
        $"{label}: {url}\n",
        $"<p style=\"margin:0 0 16px\"><a href=\"{encode(url)}\" style=\"color:#175cd3\">{encode(label)}</a></p>\n");

    /// <summary>Ends the mail.</summary>
    /// <param name="to">The address, without a name.</param>
    /// <param name="subject">One line.</param>
    /// <param name="shop">The name of the shop.</param>
    /// <param name="links">The links at the end. One without an address is left out.</param>
    public EmailMessage Build(string to, string subject, string shop, IEnumerable<(string Label, string? Url)> links)
    {
        var known = links.Where(l => !string.IsNullOrEmpty(l.Url)).Select(l => (l.Label, Url: l.Url!)).ToArray();
        // "-- ", with its space, is the sign for mail programs that the message is over.
        var textEnd = $"-- \n{shop}\n{string.Concat(known.Select(l => $"{l.Label}: {l.Url}\n"))}";
        var htmlEnd = known.Select(l => $"<a href=\"{encode(l.Url)}\" style=\"color:#667085\">{encode(l.Label)}</a>").Prepend(encode(shop));
        return new(to, subject, string.Join('\n', _text.Append(textEnd)), $"""
            <!DOCTYPE html>
            <html lang="en">
            <head><meta charset="utf-8"><meta name="viewport" content="width=device-width"><title>{encode(subject)}</title></head>
            <body style="margin:0;padding:24px;{Font}">
            <div style="max-width:560px;margin:0 auto;overflow-wrap:anywhere">
            {string.Concat(_html)}<p style="margin:24px 0 0;padding-top:16px;{Line};{Quiet}">{string.Join(" &middot; ", htmlEnd)}</p>
            </div>
            </body>
            </html>

            """);
    }

    private MailText add(string text, string html)
    {
        _text.Add(text);
        _html.Add(html);
        return this;
    }

    private static string rowOf(string name, string amount, bool isSum)
    {
        var style = $"{Line}{(isSum ? ";font-weight:600" : "")}";
        return $"<tr><td style=\"padding:8px 16px 8px 0;{style}\">{encode(name)}</td>"
            + $"<td style=\"padding:8px 0;{style};text-align:right;white-space:nowrap;vertical-align:top\">{encode(amount)}</td></tr>\n";
    }

    private static string encode(string text) => WebUtility.HtmlEncode(text);
}
