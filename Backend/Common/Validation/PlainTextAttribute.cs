using System.ComponentModel.DataAnnotations;

namespace LetsShop.Common.Validation;

/// <summary>
/// Refuses characters that nobody can see or type, such as the one with the number 0. PostgreSQL does not take that one, so it would
/// otherwise end as an error of the server.
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class PlainTextAttribute() : ValidationAttribute("The field {0} has characters that are not allowed.")
{
    /// <summary>Whether the text can have several lines.</summary>
    public bool Lines { get; init; }

    public override bool IsValid(object? value) =>
        value is not string text || !text.Any(c => char.IsControl(c) && !(Lines && c is '\n' or '\r' or '\t'));
}
