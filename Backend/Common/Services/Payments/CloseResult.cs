namespace LetsShop.Common.Services.Payments;

/// <summary>What became of an unpaid order that was to be canceled.</summary>
public enum CloseResult
{
    /// <summary>It is canceled.</summary>
    Closed,

    /// <summary>It was not unpaid any more: the customer paid in the meantime, or somebody else canceled it.</summary>
    NotUnpaid,

    /// <summary>A bank is working on the payment, so the order stays as it is.</summary>
    PaymentInProgress,

    /// <summary>It was to be paid with real money, and the shop has no live keys now. It stays as it is.</summary>
    OtherMode
}
