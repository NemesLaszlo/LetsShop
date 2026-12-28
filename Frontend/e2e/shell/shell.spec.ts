import { expect, test } from '@playwright/test';
import {
  administrator,
  basketLink,
  collectErrors,
  customer,
  isPhone,
  isWide,
  openMenu,
  useScenario,
  visitor,
} from '../support/app';
import { inMenu, testPages } from '../support/pages';

testPages([
  {
    name: 'shell-server-error',
    path: '/basket',
    heading: 'Something went wrong',
    scenario: { failStart: true },
  },
  { name: 'shell-not-found', path: '/no-such-page', heading: 'Not found' },
  { name: 'shell-no-permission', path: '/admin', heading: 'No permission' },
  {
    name: 'shell-loading',
    path: '/',
    heading: 'All products',
    scenario: { ...customer, hang: true },
    open: (page) => page.getByText('Loading').waitFor(),
  },
  {
    name: 'shell-error',
    path: '/',
    heading: 'All products',
    scenario: { ...customer, fail: 'server' },
  },
  {
    name: 'shell-offline',
    path: '/',
    heading: 'All products',
    scenario: { ...customer, fail: 'offline' },
    open: (page) => page.context().setOffline(true),
  },
  {
    name: 'shell-menu',
    path: '/basket',
    heading: 'Basket',
    scenario: administrator,
    open: openMenu,
    ...inMenu,
  },
  {
    name: 'shell-colors',
    path: '/basket',
    heading: 'Basket',
    open: (page) => page.getByRole('button', { name: /^Colors/ }).click(),
    ...inMenu,
  },
  {
    name: 'shell-short-search',
    path: '/basket',
    heading: 'Basket',
    open: async (page) => {
      await page.getByRole('searchbox').fill('a');
      await page.getByRole('searchbox').press('Enter');
    },
  },
]);

test('leads a customer through the main pages', async ({ page }) => {
  const errors = collectErrors(page);
  await useScenario(page, customer);
  await page.goto('/');
  await expect(page).toHaveTitle('Shop · LetsShop');
  for (const [name, address] of [
    ['Orders', '/orders'],
    ['Your account', '/account'],
  ]) {
    await openMenu(page);
    await page.getByRole(isPhone() ? 'link' : 'menuitem', { name, exact: true }).click();
    await expect(page).toHaveURL(address);
    // The keyboard and a screen reader continue at the new page.
    await expect(page.getByRole('heading', { level: 1, name })).toBeFocused();
    await expect(page).toHaveTitle(`${name} · LetsShop`);
  }
  await basketLink(page).click();
  await expect(page.getByRole('heading', { level: 1, name: 'Basket' })).toBeFocused();
  await page.getByRole('link', { name: 'LetsShop, start page' }).click();
  await expect(page).toHaveURL('/');
  expect(errors).toEqual([]);
});

test('has links to the main pages in a wide bar', async ({ page }) => {
  await useScenario(page, customer);
  await page.goto('/orders');
  await expect(page.getByRole('heading', { level: 1 })).toBeVisible();
  const links = page.getByRole('navigation', { name: 'Main' }).getByRole('link');
  if (!isWide()) {
    await expect(links).toHaveCount(0);
    return;
  }
  await expect(links).toHaveText(['Shop', 'Orders']);
  await expect(links.nth(1)).toHaveAttribute('aria-current', 'page');
  await expect(links.nth(0)).not.toHaveAttribute('aria-current');
});

test('a visitor signs in and comes back, and finds the basket again', async ({ page }) => {
  await useScenario(page, visitor);
  await page.goto('/products/p15');
  await page.getByRole('button', { name: 'Add to basket' }).click();
  await expect(basketLink(page)).toHaveAccessibleName('Basket, 1 item');
  if (isPhone()) await page.getByRole('button', { name: 'Open the menu' }).click();
  await page.getByRole('link', { name: 'Sign in' }).click();
  await page.getByLabel('User name').fill('anna');
  await page.getByLabel('Password', { exact: true }).fill('something');
  await page.getByRole('button', { name: 'Sign in', exact: true }).click();
  await expect(page).toHaveURL('/products/p15');
  // Three were in the basket of the account.
  await expect(basketLink(page)).toHaveAccessibleName('Basket, 4 items');

  await openMenu(page);
  await page.getByRole(isPhone() ? 'button' : 'menuitem', { name: 'Sign out' }).click();
  await expect(page).toHaveURL('/');
  await expect(basketLink(page)).toHaveAccessibleName('Basket, empty');
});

test('the menu gives the focus back when it is closed', async ({ page }) => {
  test.skip(!isPhone(), 'only a phone has it');
  await useScenario(page, visitor);
  await page.goto('/');
  const button = page.getByRole('button', { name: 'Open the menu' });
  await button.click();
  await expect(page.getByRole('dialog', { name: 'Menu' })).toBeVisible();
  await page.keyboard.press('Escape');
  await expect(page.getByRole('dialog')).toHaveCount(0);
  await expect(button).toBeFocused();
});

test('searches from every page', async ({ page }) => {
  await useScenario(page, customer);
  await page.goto('/orders');
  const search = page.getByRole('searchbox', { name: 'Search products' });
  await search.fill('g');
  await search.press('Enter');
  await expect(page.getByText('Type at least 2 characters.')).toBeVisible();
  await expect(page).toHaveURL('/orders');
  await search.fill('glove');
  await search.press('Enter');
  await expect(page).toHaveURL('/?search=glove');
  await expect(page.getByRole('searchbox')).toHaveValue('glove');
  await page.getByRole('button', { name: 'Clear the search' }).click();
  await expect(page).toHaveURL('/');
  await expect(page.getByText('Showing 1 to 12 of 18')).toBeVisible();
});

test('has no search in the checkout', async ({ page }) => {
  await useScenario(page, customer);
  await page.goto('/checkout');
  await expect(page.getByRole('heading', { level: 1, name: 'Address' })).toBeVisible();
  await expect(page.getByRole('searchbox')).toHaveCount(0);
});

test('says that payments are simulated, as long as they are', async ({ page }) => {
  await useScenario(page, visitor);
  for (const path of ['/', '/login']) {
    await page.goto(path);
    await expect(page.getByText('Demo shop: payments are simulated')).toBeVisible();
  }
});

test('does not say so when they are real', async ({ page }) => {
  await useScenario(page, { payments: 'Stripe' });
  await page.goto('/');
  await expect(page.getByRole('heading', { level: 1 })).toBeVisible();
  await expect(page.getByText('Demo shop: payments are simulated')).toHaveCount(0);
});

test('the footer has the links that the seller set', async ({ page }) => {
  await useScenario(page, visitor);
  await page.goto('/');
  const links = page.getByRole('contentinfo').getByRole('link');
  await expect(links).toHaveText(['Contact', 'Returns', 'Terms', 'Privacy']);
  await expect(links.first()).toHaveAttribute('href', 'mailto:hello@example.com');
});

test('the skip link leads to the content', async ({ page }) => {
  test.skip(isPhone(), 'needs a keyboard');
  await useScenario(page, customer);
  await page.goto('/orders');
  await expect(page.getByRole('heading', { level: 1 })).toBeVisible();
  await page.keyboard.press('Tab');
  await expect(page.getByRole('link', { name: 'Skip to content' })).toBeFocused();
  await page.keyboard.press('Enter');
  await expect(page.getByRole('heading', { level: 1 })).toBeFocused();
});

test('keeps the chosen colors after a reload', async ({ page }) => {
  await useScenario(page, visitor);
  await page.goto('/');
  await page.getByRole('button', { name: /^Colors/ }).click();
  await page.getByRole('menuitemradio', { name: 'Dark' }).click();
  await page.reload();
  await expect(page.locator('html')).toHaveCSS('color-scheme', 'dark');
});

test('says when the connection is gone', async ({ page, context }) => {
  await useScenario(page, customer);
  await page.goto('/orders');
  await expect(page.getByRole('heading', { level: 1 })).toBeVisible();
  await context.setOffline(true);
  await expect(page.getByText('Offline', { exact: true })).toBeVisible();
  await context.setOffline(false);
  await expect(page.getByText('Offline', { exact: true })).toHaveCount(0);
});

test('shows the error page when the code of a page cannot be loaded', async ({ page }) => {
  await useScenario(page, customer);
  let broken = true;
  await page.route('**/chunk-*.js', (route) => (broken ? route.abort() : route.continue()));
  await page.goto('/orders');
  await expect(page.getByText('The server does not answer')).toBeVisible();
  await expect(page).toHaveURL('/orders');
  broken = false;
  await page.getByRole('button', { name: 'Try again' }).click();
  await expect(page.getByRole('heading', { level: 1, name: 'Orders' })).toBeVisible();
});

test('shows the error page when the application is open and the code of the next page is gone', async ({
  page,
}) => {
  await useScenario(page, administrator);
  await page.goto('/');
  await expect(page.getByRole('heading', { level: 1, name: 'All products' })).toBeVisible();
  // The pages of the administration are the ones that are not loaded ahead.
  let broken = true;
  await page.route('**/chunk-*.js', (route) => (broken ? route.abort() : route.continue()));
  await openMenu(page);
  await page.getByRole(isPhone() ? 'link' : 'menuitem', { name: 'Manage the shop' }).click();
  await expect(page.getByText('The server does not answer')).toBeVisible();
  broken = false;
  await page.getByRole('button', { name: 'Try again' }).click();
  await expect(page).toHaveURL('/admin');
  await expect(page.getByRole('heading', { level: 1, name: 'Overview' })).toBeVisible();
});

test('a prepared link does not lead to another site', async ({ page }) => {
  await useScenario(page, visitor);
  await page.goto('/server-error?returnUrl=/.//evil.example');
  await page.getByRole('button', { name: 'Try again' }).click();
  await expect(page).toHaveURL('/');
});
