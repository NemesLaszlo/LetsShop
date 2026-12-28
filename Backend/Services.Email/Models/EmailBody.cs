namespace LetsShop.Services.Email.Models;

/// <summary>What a mail says.</summary>
/// <param name="Text">For programs that show no HTML.</param>
/// <param name="Html">The same as HTML, if there is one.</param>
public sealed record EmailBody(string Text, string? Html);
