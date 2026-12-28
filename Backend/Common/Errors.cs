using CommonLibraries;
using LetsShop.Common.Settings;
using Microsoft.AspNetCore.Http;

namespace LetsShop.Common;

/// <summary>
/// Creates the errors of the API: <c>throw Errors.OrderNotFound()</c>. A message is always the same text. What a person typed or what
/// belongs to one order goes into the details, because messages are kept for administrators and details are not.
/// </summary>
public static class Errors
{
    /// <param name="details">What happened, only when <c>UseDetailedExceptions</c> allows it.</param>
    public static AppException Unexpected(object? details = null) =>
        new AppException<ErrorCode>(ErrorCode.Unexpected, details, "Something went wrong.", StatusCodes.Status500InternalServerError);

    /// <summary>For an endpoint that is described but does nothing yet.</summary>
    public static AppException NotBuiltYet() =>
        new AppException<ErrorCode>(ErrorCode.Unexpected, "The shop cannot do this yet.", StatusCodes.Status501NotImplemented);

    /// <param name="message">What is wrong with the input.</param>
    /// <param name="details">The fields and their messages, if there are any.</param>
    /// <param name="status">A more exact status, if there is one.</param>
    public static AppException InvalidInput(string message, object? details = null, int status = StatusCodes.Status400BadRequest) =>
        new AppException<ErrorCode>(ErrorCode.InvalidInput, details, message, status);

    public static AppException LoginRequired() =>
        new AppException<ErrorCode>(ErrorCode.LoginRequired, "Log in first.", StatusCodes.Status401Unauthorized);

    public static AppException Forbidden() =>
        new AppException<ErrorCode>(ErrorCode.Forbidden, "This is not allowed.", StatusCodes.Status403Forbidden);

    public static AppException NotFound(string message) => notFound(ErrorCode.NotFound, message);

    public static AppException TooManyRequests() =>
        new AppException<ErrorCode>(ErrorCode.TooManyRequests, "Too many requests. Wait a moment.", StatusCodes.Status429TooManyRequests);

    /// <summary>The store with the pictures does not answer.</summary>
    public static AppException FileStoreUnavailable() => unavailable(ErrorCode.FileStoreUnavailable, "The files cannot be reached.");

    // Products and their pictures

    /// <summary>Also for a product that is switched off, unless an administrator asks.</summary>
    public static AppException ProductNotFound() => notFound(ErrorCode.ProductNotFound, "There is no such product.");

    public static AppException BrandNotFound() => notFound(ErrorCode.BrandNotFound, "There is no such brand.");

    public static AppException ProductTypeNotFound() => notFound(ErrorCode.ProductTypeNotFound, "There is no such type of product.");

    /// <summary>Another brand or type has the name, perhaps with other capital letters.</summary>
    public static AppException NameTaken() => conflict(ErrorCode.NameTaken, "This name is taken.");

    public static AppException BrandInUse() => conflict(ErrorCode.BrandInUse, "Products use this brand.");

    public static AppException ProductTypeInUse() => conflict(ErrorCode.ProductTypeInUse, "Products use this type.");

    public static AppException StockWouldBeNegative() => conflict(ErrorCode.StockWouldBeNegative, "There are fewer in stock.");

    public static AppException PictureNotFound() => notFound(ErrorCode.PictureNotFound, "There is no such picture.");

    /// <summary>More bytes than <see cref="PictureLimits.MaxUploadBytes"/>.</summary>
    public static AppException PictureTooLarge() =>
        new AppException<ErrorCode>(ErrorCode.PictureTooLarge, "The file is too large.", StatusCodes.Status413PayloadTooLarge);

    /// <summary>The content is no JPEG, PNG or WebP, whatever the name of the file says.</summary>
    public static AppException PictureNotAPicture() =>
        new AppException<ErrorCode>(ErrorCode.PictureNotAPicture, "The file is no JPEG, PNG or WebP picture.", StatusCodes.Status400BadRequest);

    public static AppException PictureTooManyPixels() =>
        new AppException<ErrorCode>(ErrorCode.PictureTooManyPixels, "The picture has too many pixels.", StatusCodes.Status400BadRequest);

    /// <summary>The product has <see cref="PictureLimits.MaxPictures"/> pictures.</summary>
    public static AppException PictureLimitReached() => conflict(ErrorCode.PictureLimitReached, "The product has as many pictures as it can have.");

    /// <summary>The server is busy with other pictures.</summary>
    public static AppException PictureBusy() =>
        new AppException<ErrorCode>(ErrorCode.PictureBusy, "Too many pictures are being processed.", StatusCodes.Status429TooManyRequests);

    // Basket and checkout

    /// <param name="productId">The product.</param>
    /// <param name="available">How many are left.</param>
    public static AppException NotEnoughStock(Guid productId, int available) =>
        conflict(ErrorCode.NotEnoughStock, "There are not enough in stock.", new { ProductId = productId, Available = available });

    public static AppException BasketFull() => conflict(ErrorCode.BasketFull, "The basket has as many products as it can have.");

    public static AppException BasketEmpty() => conflict(ErrorCode.BasketEmpty, "The basket is empty.");

    /// <param name="productIds">Those that the shop does not sell any more.</param>
    public static AppException ProductUnavailable(IReadOnlyCollection<Guid> productIds) =>
        conflict(ErrorCode.ProductUnavailable, "A product is not sold any more.", new { ProductIds = productIds });

    /// <summary>Also for the address of somebody else.</summary>
    public static AppException AddressNotFound() => notFound(ErrorCode.AddressNotFound, "There is no such address.");

    public static AppException AddressLimitReached() => conflict(ErrorCode.AddressLimitReached, "The account has as many addresses as it can have.");

    public static AppException CountryNotServed() => conflict(ErrorCode.CountryNotServed, "The shop does not ship to this country.");

    public static AppException DeliveryMethodNotFound() => notFound(ErrorCode.DeliveryMethodNotFound, "There is no such delivery method.");

    /// <param name="total">What the order costs now.</param>
    public static AppException TotalChanged(long total) => conflict(ErrorCode.TotalChanged, "The total is another one now.", new { Total = total });

    /// <summary>The checkout has an order already, which was canceled, paid or had another total.</summary>
    public static AppException CheckoutUsed() => conflict(ErrorCode.CheckoutUsed, "This checkout has an order already.");

    public static AppException CheckoutBusy() => conflict(ErrorCode.CheckoutBusy, "Another checkout of this account is running.");

    // Orders and payments

    /// <summary>Also for the order of somebody else.</summary>
    public static AppException OrderNotFound() => notFound(ErrorCode.OrderNotFound, "There is no such order.");

    /// <summary>What was asked for does not fit the state of the order, which may have changed a moment ago.</summary>
    public static AppException OrderWrongStatus() => conflict(ErrorCode.OrderWrongStatus, "The order is in another state.");

    /// <summary>The order belongs to live keys of Stripe and the shop has test keys now, or the other way round.</summary>
    public static AppException OrderOfOtherMode() => conflict(ErrorCode.OrderOfOtherMode, "The order belongs to other payment settings.");

    public static AppException PaymentsNotConfigured() => conflict(ErrorCode.PaymentsNotConfigured, "Payments are not set up.");

    /// <summary>A bank is working on the payment.</summary>
    public static AppException PaymentInProgress() => conflict(ErrorCode.PaymentInProgress, "The payment is not finished.");

    /// <summary>Stripe does not answer.</summary>
    public static AppException PaymentUnavailable() => unavailable(ErrorCode.PaymentUnavailable, "The payment service does not answer.");

    /// <summary>Stripe takes no payment as small as the total.</summary>
    public static AppException AmountTooSmall() => conflict(ErrorCode.AmountTooSmall, "The total is too small for a payment.");

    /// <param name="refundable">How much can still be paid back.</param>
    public static AppException RefundTooHigh(long refundable) =>
        conflict(ErrorCode.RefundTooHigh, "This is more than can be paid back.", new { Refundable = refundable });

    /// <summary>A bank holds the money because of a dispute.</summary>
    public static AppException RefundDisputed() => conflict(ErrorCode.RefundDisputed, "The payment is disputed.");

    private static AppException<ErrorCode> notFound(ErrorCode code, string message) => new(code, message, StatusCodes.Status404NotFound);

    private static AppException<ErrorCode> conflict(ErrorCode code, string message, object? details = null) =>
        new(code, details, message, StatusCodes.Status409Conflict);

    private static AppException<ErrorCode> unavailable(ErrorCode code, string message) =>
        new(code, message, StatusCodes.Status503ServiceUnavailable);
}
