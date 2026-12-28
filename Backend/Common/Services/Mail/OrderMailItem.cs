namespace LetsShop.Common.Services.Mail;

/// <summary>A line of an order in a mail.</summary>
/// <param name="Name">The product, as it was called when the order was placed.</param>
/// <param name="Quantity">How many.</param>
/// <param name="LineTotal">What they cost together, in the smallest unit of the currency.</param>
public sealed record OrderMailItem(string Name, int Quantity, long LineTotal);
