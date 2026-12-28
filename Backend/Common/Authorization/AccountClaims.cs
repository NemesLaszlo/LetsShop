using System.Security.Claims;

namespace LetsShop.Common.Authorization;

/// <summary>Reads who sent a request.</summary>
public static class AccountClaims
{
    /// <summary>The account of the request.</summary>
    /// <exception cref="CommonLibraries.AppException"><see cref="ErrorCode.LoginRequired"/>: nobody is signed in.</exception>
    public static Guid GetAccountId(this ClaimsPrincipal user) => user.FindAccountId() ?? throw Errors.LoginRequired();

    /// <summary>The account of the request, or null for a visitor.</summary>
    public static Guid? FindAccountId(this ClaimsPrincipal user) =>
        Guid.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
}
