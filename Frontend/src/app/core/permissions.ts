import { SignedInUser } from '../api/account-api';

/**
 * What somebody can be allowed to do, by the names of the server. A new one is added there first, then here, and then to what
 * needs it: the routes (`needs`), the entry of the menu (layout/navigation.ts) and the buttons (`Session.has`).
 *
 * Which permission includes which others is only known to the server: the user already comes with all of them.
 */
export type Permission =
  /** Products, brands, types, pictures, stock and delivery methods. */
  | 'CatalogAdmin'
  /** See all orders, and the overview. */
  | 'OrderReader'
  /** Ship, cancel and refund orders, write notes, and see refunds and disputes. */
  | 'OrderAdmin'
  /** See the accounts. */
  | 'UserReader'
  /** Disable and delete accounts, and make links for a new password, but only for accounts without a permission. */
  | 'UserAdmin'
  | 'AuditReader'
  | 'ErrorAuditReader'
  | 'LogFilesReader'
  | 'StatusReader'
  /** Everything. Only this one gives permissions to others and changes the settings. */
  | 'SuperAdmin';

export function holds(user: SignedInUser | null, permission: Permission): boolean {
  return !!user && user.permissions.includes(permission);
}
