import { expect, Page, test } from '@playwright/test';
import {
  administrator,
  customer,
  isPhone,
  isWide,
  openMenu,
  useScenario,
  visitor,
} from '../support/app';
import { testPages } from '../support/pages';

testPages([
  {
    name: 'admin-menu',
    path: '/admin',
    heading: 'Overview',
    scenario: administrator,
    // The other form of the menu: the drawer where there is only a rail or nothing, the rail where there are names
    open: (page) => page.getByRole('button', { name: /^(Open the menu|Show )/ }).click(),
    fixed: true,
  },
  {
    name: 'admin-menu-short',
    path: '/admin',
    heading: 'API errors',
    // May only read what happened on the server
    scenario: { user: 'lucas' },
  },
]);

const shop = [
  'Overview',
  'Orders',
  'Refunds',
  'Disputes',
  'Products',
  'Brands',
  'Types',
  'Delivery methods',
];
const all = [...shop, 'Users', 'Audit', 'API errors', 'Log files', 'Status', 'Settings'];

/** The links of the menu, which a phone has to open first. */
async function menuLinks(page: Page) {
  if (isPhone()) await page.getByRole('button', { name: 'Open the menu' }).click();
  const name = isPhone() ? 'Menu' : 'Manage the shop';
  return page.getByRole('navigation', { name }).getByRole('link');
}

test('the menu leads to every page', async ({ page }) => {
  await useScenario(page, administrator);
  await page.goto('/admin');
  for (const name of [...all.slice(1), all[0]]) {
    const links = await menuLinks(page);
    await expect(links).toHaveText(all);
    await links.filter({ hasText: name }).first().click();
    await expect(page.getByRole('heading', { level: 1, name })).toBeFocused();
    await expect(page.getByRole('dialog')).toHaveCount(0);
  }
});

// The people of api/demo/people.ts, one for each kind of work
for (const [user, start, pages] of [
  ['vera', '/admin/products', ['Products', 'Brands', 'Types', 'Delivery methods']],
  ['jonas', '/admin', ['Overview', 'Orders', 'Refunds', 'Disputes']],
  ['priya', '/admin', ['Overview', 'Orders']],
  ['tomas', '/admin/users', ['Users']],
  ['ines', '/admin/audit', ['Audit']],
  ['lucas', '/admin/api-errors', ['API errors', 'Log files', 'Status']],
] as const) {
  test(`"Manage the shop" leads ${user} to the pages of their work`, async ({ page }) => {
    await useScenario(page, { user });
    await page.goto('/');
    await openMenu(page);
    const role = isPhone() ? 'link' : 'menuitem';
    await page.getByRole(role, { name: 'Manage the shop' }).click();
    await expect(page).toHaveURL(start);
    await expect(await menuLinks(page)).toHaveText([...pages]);
    await page.goto('/admin/settings');
    await expect(page.getByText('You may not open this')).toBeVisible();
    await expect(page).toHaveURL('/admin/settings');
  });
}

test('a customer has no entry and cannot open the pages', async ({ page }) => {
  await useScenario(page, customer);
  for (const path of ['/admin', '/admin/orders/o1']) {
    await page.goto(path);
    await expect(page.getByText('You may not open this')).toBeVisible();
    await expect(page.getByRole('navigation', { name: 'Manage the shop' })).toHaveCount(0);
  }
  await openMenu(page);
  await expect(page.getByText('Your account')).toBeVisible();
  await expect(page.getByText('Manage the shop')).toHaveCount(0);
});

test('a visitor signs in first', async ({ page }) => {
  await useScenario(page, visitor);
  await page.goto('/admin/orders/o1');
  await expect(page).toHaveURL('/login?returnUrl=%2Fadmin%2Forders%2Fo1');
});

test('remembers that the names of the menu are closed', async ({ page }) => {
  test.skip(!isWide(), 'only a wide page has the names');
  await useScenario(page, administrator);
  await page.goto('/admin');
  await page.getByRole('button', { name: 'Show only the icons of the menu' }).click();
  await page.reload();
  await expect(page.getByRole('button', { name: 'Show the names of the menu' })).toBeVisible();
});
