import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router, Routes } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { of } from 'rxjs';
import { AccountApi } from '../../api/account-api';
import { signedInGuard } from '../../core/guards';
import { links } from '../../core/links';
import { Permission } from '../../core/permissions';
import adminRoutes from './routes';
import { AdminMenu } from '../../layout/admin-menu';
import { adminNavigation } from '../../layout/navigation';

/** What each permission opens, written down a second time on purpose: a change of one side alone fails here. */
const opens: Record<Exclude<Permission, 'SuperAdmin'>, string[]> = {
  CatalogAdmin: ['/admin/products', '/admin/brands', '/admin/types', '/admin/delivery-methods'],
  OrderReader: ['/admin', '/admin/orders'],
  OrderAdmin: ['/admin/refunds', '/admin/disputes'],
  UserReader: ['/admin/users'],
  // Only buttons on a page that UserReader opens
  UserAdmin: [],
  AuditReader: ['/admin/audit'],
  ErrorAuditReader: ['/admin/api-errors'],
  LogFilesReader: ['/admin/log-files'],
  StatusReader: ['/admin/status'],
};
const all = Object.keys(opens) as (keyof typeof opens)[];
const addresses = adminNavigation.flatMap(({ entries }) => entries.map(({ link }) => link));
const pages = (adminRoutes as Routes).flatMap(({ children }) => children ?? []);

@Component({ template: '' })
class Page {}

function signIn(permissions: Permission[]) {
  // The guards are what is tested, so an empty page stands in for each real one.
  const children: Routes = pages.map(({ path, pathMatch, canActivate }) => ({
    path,
    pathMatch,
    canActivate,
    component: Page,
  }));
  TestBed.configureTestingModule({
    providers: [
      provideRouter([
        { path: 'admin', canActivate: [signedInGuard], children },
        { path: links.forbidden.slice(1), component: Page },
      ]),
      { provide: AccountApi, useValue: { me: () => of({ id: 'u1', permissions }) } },
    ],
  });
}

/** Those of all addresses in the menu that really open. */
async function opened(): Promise<string[]> {
  const harness = await RouterTestingHarness.create();
  const router = TestBed.inject(Router);
  const found: string[] = [];
  for (const address of addresses) {
    await harness.navigateByUrl(address);
    if (router.routerState.snapshot.url === address) found.push(address);
  }
  return found;
}

const shown = () =>
  TestBed.inject(AdminMenu)
    .groups()
    .flatMap(({ entries }) => entries.map(({ link }) => link));

describe('AdminMenu', () => {
  it.each(all)('with %s alone, shows and opens only its pages', async (permission) => {
    signIn([permission]);
    expect(await opened()).toEqual(opens[permission]);
    expect(shown()).toEqual(opens[permission]);
  });

  it('has the settings only for SuperAdmin', async () => {
    signIn(all);
    expect(await opened()).toEqual(addresses.filter((address) => address !== '/admin/settings'));
    TestBed.resetTestingModule();
    signIn([...all, 'SuperAdmin']);
    expect(await opened()).toEqual(addresses);
    expect(shown()).toEqual(addresses);
  });

  it('starts with the first page that somebody may open', async () => {
    signIn(['LogFilesReader', 'StatusReader']);
    const harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/admin');
    expect(TestBed.inject(Router).url).toBe('/admin/log-files');
    expect(TestBed.inject(AdminMenu).start()).toBe('/admin/log-files');
  });

  it('has nothing for a customer', async () => {
    signIn([]);
    expect(await opened()).toEqual([]);
    expect(TestBed.inject(AdminMenu).start()).toBeUndefined();
  });

  it('leaves no page without a guard', () => {
    expect(pages.length).toBeGreaterThanOrEqual(addresses.length);
    expect(pages.filter(({ canActivate }) => !canActivate?.length)).toEqual([]);
  });
});
