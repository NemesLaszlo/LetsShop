namespace LetsShop.Common.Services.Mail;

/// <summary>
/// The pages of the frontend that mails link to. The router of the frontend has the same paths. In a mail,
/// <c>HttpSettings:PublicUrl</c> stands before them.
/// </summary>
public static class Links
{
    /// <summary>With the token behind it: <c>?token=</c>.</summary>
    public const string ConfirmEmail = "/confirm-email";

    /// <summary>With the token behind it: <c>?token=</c>.</summary>
    public const string ResetPassword = "/reset-password";

    /// <summary>The page of an order for its buyer.</summary>
    public static string Order(Guid id) => $"/orders/{id}";

    /// <summary>The page of an order for administrators.</summary>
    public static string AdminOrder(Guid id) => $"/admin/orders/{id}";
}
