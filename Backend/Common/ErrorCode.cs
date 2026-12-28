namespace LetsShop.Common;

/// <summary>
/// The errors that a caller can tell apart. The frontend chooses its text by them, so names are only added. <see cref="Errors"/> has
/// a method for each one, with its text and its status.
/// </summary>
public enum ErrorCode
{
    Unexpected,
    InvalidInput,
    LoginRequired,
    Forbidden,
    NotFound,
    TooManyRequests,
    FileStoreUnavailable,

    // Products and their pictures
    ProductNotFound,
    BrandNotFound,
    ProductTypeNotFound,
    NameTaken,
    BrandInUse,
    ProductTypeInUse,
    StockWouldBeNegative,
    PictureNotFound,
    PictureTooLarge,
    PictureNotAPicture,
    PictureTooManyPixels,
    PictureLimitReached,
    PictureBusy,

    // Basket and checkout
    NotEnoughStock,
    BasketFull,
    BasketEmpty,
    ProductUnavailable,
    AddressNotFound,
    AddressLimitReached,
    CountryNotServed,
    DeliveryMethodNotFound,
    TotalChanged,
    CheckoutUsed,
    CheckoutBusy,

    // Orders and payments
    OrderNotFound,
    OrderWrongStatus,
    OrderOfOtherMode,
    PaymentsNotConfigured,
    PaymentInProgress,
    PaymentUnavailable,
    AmountTooSmall,
    RefundTooHigh,
    RefundDisputed
}
