import { IsActiveMatchOptions } from '@angular/router';
import { links } from '@constants/links';
import { Permission } from '../core/permissions';

export interface NavigationEntry {
  label: string;
  link: string;
  /** The name of an icon. */
  icon: string;
  /** Only this page is the current one, not those below it. */
  exact?: boolean;
}

export interface NavigationGroup<TEntry = NavigationEntry> {
  label: string;
  entries: readonly TEntry[];
}

/** A page of the administration, for those who have the permission. */
export interface AdminEntry extends NavigationEntry {
  permission: Permission;
}

/** With a search or a filter in the address, it is still the same page. */
export const samePage: IsActiveMatchOptions = {
  paths: 'exact',
  queryParams: 'ignored',
  matrixParams: 'ignored',
  fragment: 'ignored',
};
export const pageOrBelow: IsActiveMatchOptions = { ...samePage, paths: 'subset' };

export const shopNavigation: readonly NavigationEntry[] = [
  { label: 'Shop', link: links.shop, icon: 'shop', exact: true },
  { label: 'Orders', link: links.orders, icon: 'orders' },
];

export const accountEntry: NavigationEntry = {
  label: 'Your account',
  link: links.account,
  icon: 'account',
};

/**
 * The menu of the administration. `AdminMenu` leaves out what the signed-in user may not open. The routes of the features ask
 * for the same permissions; a test compares the two. The icons are loaded with the pages (features/admin/routes.ts).
 */
export const adminNavigation: readonly NavigationGroup<AdminEntry>[] = [
  {
    label: 'Shop',
    entries: [
      {
        label: 'Overview',
        link: links.admin,
        icon: 'overview',
        permission: 'OrderReader',
        exact: true,
      },
      { label: 'Orders', link: links.adminOrders, icon: 'orders', permission: 'OrderReader' },
      { label: 'Refunds', link: '/admin/refunds', icon: 'refunds', permission: 'OrderAdmin' },
      { label: 'Disputes', link: '/admin/disputes', icon: 'disputes', permission: 'OrderAdmin' },
      {
        label: 'Products',
        link: links.adminProducts,
        icon: 'products',
        permission: 'CatalogAdmin',
      },
      { label: 'Brands', link: '/admin/brands', icon: 'brands', permission: 'CatalogAdmin' },
      { label: 'Types', link: '/admin/types', icon: 'types', permission: 'CatalogAdmin' },
      {
        label: 'Delivery methods',
        link: '/admin/delivery-methods',
        icon: 'delivery',
        permission: 'CatalogAdmin',
      },
    ],
  },
  {
    label: 'Administration',
    entries: [
      { label: 'Users', link: '/admin/users', icon: 'users', permission: 'UserReader' },
      { label: 'Audit', link: '/admin/audit', icon: 'audit', permission: 'AuditReader' },
      {
        label: 'API errors',
        link: '/admin/api-errors',
        icon: 'api-errors',
        permission: 'ErrorAuditReader',
      },
      {
        label: 'Log files',
        link: '/admin/log-files',
        icon: 'log-files',
        permission: 'LogFilesReader',
      },
      { label: 'Status', link: '/admin/status', icon: 'status', permission: 'StatusReader' },
      { label: 'Settings', link: '/admin/settings', icon: 'admin', permission: 'SuperAdmin' },
    ],
  },
];
