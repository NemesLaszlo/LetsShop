namespace LetsShop.Common.Authorization;

/// <summary>
/// What an account may do. An endpoint names the one permission it needs: <c>[Authorize(nameof(Permission.OrderAdmin))]</c>.
/// Everybody who holds it, directly or through another one, gets in; the answer to the others is 403.
/// </summary>
/// <remarks>
/// To add one: its value here with a comment, its line in <see cref="PermissionTree"/>, and its name and sentence for the page Users of
/// the frontend. They are stored by name, so the order does not matter, but a new name for an old one takes it away from everybody.
/// </remarks>
public enum Permission
{
    /// <summary>Signed in, and nothing more: the own basket, addresses and orders. Every account has it without being given it.</summary>
    Public,

    /// <summary>The page Users: the accounts, their permissions, and whether they are disabled.</summary>
    UserReader,

    /// <summary>
    /// Disable and enable accounts, create links for a new password, delete. Not for accounts that hold more than <see cref="Public"/>:
    /// a link for the password of an administrator would be a way to become one.
    /// </summary>
    UserAdmin,

    /// <summary>The page Audit and its export: who changed what.</summary>
    AuditReader,

    /// <summary>The page API errors and its export.</summary>
    ErrorAuditReader,

    /// <summary>The page Log files.</summary>
    LogFilesReader,

    /// <summary>The page Status: jobs, file store, mail and payments.</summary>
    StatusReader,

    /// <summary>What the shop sells and how it ships: products, their stock and pictures, brands, types and delivery methods.</summary>
    CatalogAdmin,

    /// <summary>The overview of the shop and the orders of all customers, with their names and addresses.</summary>
    OrderReader,

    /// <summary>Ship, deliver and cancel orders, write notes and clear what needs attention, pay money back, and see refunds and disputes.</summary>
    OrderAdmin,

    /// <summary>Everything. Only this one gives and takes permissions and changes the page Settings.</summary>
    SuperAdmin
}
