using System.ComponentModel.DataAnnotations;
using LetsShop.Common.Validation;

namespace LetsShop.Services.Orders.Models.History.DTOs;

/// <summary>A note of an administrator, which can also clear what needed attention.</summary>
public class AddNoteDTO
{
    [Required, StringLength(OrderEvent.NoteLength), PlainText]
    public required string Text { get; init; }

    /// <summary>
    /// The newest entry of <c>openAttention</c> that the page showed. It and the older ones are cleared; one that came meanwhile stays
    /// open. Null clears nothing.
    /// </summary>
    public Guid? ClearAttentionUpTo { get; init; }
}
