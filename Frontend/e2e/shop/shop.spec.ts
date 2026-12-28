import { expect, Page, test } from '@playwright/test';
import { basketLink, changeScenario, isPhone, isWide, useScenario, visitor } from '../support/app';
import { testPages } from '../support/pages';

/** The sheet on a phone and the list of a field elsewhere. */
async function openChoices(page: Page): Promise<void> {
  if (isPhone()) await page.getByRole('button', { name: /^Filter/ }).click();
  else await page.getByRole('combobox', { name: 'Sort by' }).click();
}

/** Chooses in the sheet, in a field or in the column, whatever this size has. */
async function choose(
  page: Page,
  part: 'Brand' | 'Type' | 'Sort by',
  choice: string,
): Promise<void> {
  if (isPhone()) {
    await openChoices(page);
    await page.getByRole('list', { name: part }).getByRole('link', { name: choice }).click();
    await page.getByRole('button', { name: /^Show \d+ products?$/ }).click();
  } else if (isWide() && part !== 'Sort by') {
    await page.getByRole('list', { name: part }).getByRole('link', { name: choice }).click();
  } else {
    await page.getByRole('combobox', { name: part }).click();
    await page.getByRole('option', { name: choice }).click();
  }
}

const products = (page: Page) => page.locator('app-product-card h2');

testPages([
  { name: 'shop-list', path: '/', heading: 'All products' },
  { name: 'shop-second-page', path: '/?page=2', heading: 'All products', scenario: visitor },
  { name: 'shop-search', path: '/?search=glove', heading: 'Results for “glove”' },
  { name: 'shop-nothing-found', path: '/?search=sled', heading: 'Results for “sled”' },
  { name: 'shop-filtered', path: '/?brand=b4&type=t3&sort=price', heading: 'Products' },
  { name: 'shop-no-match', path: '/?brand=b2&type=t4', heading: 'Products' },
  {
    name: 'shop-filter-open',
    path: '/?search=glove&brand=b4',
    heading: 'Results for “glove”',
    open: openChoices,
    fixed: true,
    // An open list of a field lies outside of every landmark, which is a rule of good practice and not of WCAG.
    skippedRules: ['region'],
  },
  { name: 'shop-empty', path: '/', heading: 'All products', scenario: { empty: true } },
  { name: 'shop-product', path: '/products/p1', heading: 'Longridge 158' },
  { name: 'shop-product-low', path: '/products/p2', heading: 'Evenfall 154' },
  { name: 'shop-product-sold-out', path: '/products/p3', heading: 'Tarn 149' },
  { name: 'shop-product-gone', path: '/products/none', heading: 'Product' },
  {
    name: 'shop-toast',
    path: '/',
    heading: 'All products',
    open: async (page) => {
      await page.getByRole('button', { name: 'Add Bracken Dial to basket' }).click();
      await page.getByText('Bracken Dial is in your basket').waitFor();
    },
    fixed: true,
  },
]);

test('adds from the list, and leads to the basket', async ({ page }) => {
  await useScenario(page, visitor);
  await page.goto('/');
  await page.getByRole('button', { name: 'Add Bracken Dial to basket' }).click();
  await expect(basketLink(page)).toHaveAccessibleName('Basket, 1 item');
  await page.getByRole('button', { name: 'Open basket' }).click();
  await expect(page).toHaveURL('/basket');
  await expect(page.getByRole('link', { name: 'Bracken Dial' })).toBeVisible();
});

test('opens a product and goes back to the same page of the list', async ({ page }) => {
  await useScenario(page, visitor);
  await page.goto('/');
  await page.getByRole('button', { name: 'Page 2' }).click();
  await expect(page.getByText('Showing 13 to 18 of 18')).toBeVisible();
  await page.getByRole('link', { name: 'Watch Cap' }).click();
  await expect(page).toHaveTitle('Watch Cap · LetsShop');
  await expect(page.getByRole('heading', { level: 1, name: 'Watch Cap' })).toBeVisible();
  await page.goBack();
  await expect(page).toHaveURL('/?page=2');
  await expect(page).toHaveTitle('Shop · LetsShop');
});

test('does not offer more than there are', async ({ page }) => {
  await useScenario(page, visitor);
  await page.goto('/products/p2');
  await expect(page.getByText('Only 3 left')).toBeVisible();
  const more = page.getByRole('button', { name: 'More of Evenfall 154' });
  await more.click();
  await more.click();
  await expect(more).toBeDisabled();
  await page.getByRole('button', { name: 'Add to basket' }).click();
  await expect(basketLink(page)).toHaveAccessibleName('Basket, 3 items');
  await page.getByRole('button', { name: 'Add to basket' }).click();
  await expect(page.getByRole('button', { name: 'Close' })).toBeVisible();
  await expect(basketLink(page)).toHaveAccessibleName('Basket, 3 items');
});

test('filters by brand and type, and shows everything again after a reset', async ({ page }) => {
  await useScenario(page, visitor);
  await page.goto('/?page=2');
  await choose(page, 'Brand', 'Quillfrost');
  await expect(products(page)).toHaveText([
    'Coldwater Split 161',
    'Pathfinder Glove',
    'Two-Tone Pom',
  ]);
  await choose(page, 'Type', 'Gloves');
  await expect(products(page)).toHaveText(['Pathfinder Glove']);
  await expect(page).toHaveURL('/?brand=b4&type=t3');
  await page.reload();
  await expect(products(page)).toHaveText(['Pathfinder Glove']);

  await page.getByRole('button', { name: 'Remove Quillfrost' }).click();
  await expect(products(page)).toHaveCount(5);
  await expect(page.getByRole('heading', { level: 1 })).toBeFocused();
  await page.goBack();
  await expect(products(page)).toHaveText(['Pathfinder Glove']);
  await page.getByRole('button', { name: 'Reset' }).click();
  await expect(page).toHaveURL('/');
  await expect(page.getByText('Showing 1 to 12 of 18')).toBeVisible();
});

test('sorts by price and keeps that on the next page', async ({ page }) => {
  await useScenario(page, visitor);
  await page.goto('/');
  await choose(page, 'Sort by', 'Price, high to low');
  await expect(products(page).first()).toHaveText('Coldwater Split 161');
  await page.getByRole('button', { name: 'Page 2' }).click();
  await expect(products(page).last()).toHaveText('Watch Cap');
  await expect(page).toHaveURL('/?sort=price-down&page=2');
  await choose(page, 'Sort by', 'Name');
  await expect(products(page).first()).toHaveText('Bracken Dial');
  await expect(page).toHaveURL('/');
});

test('searches, filters what was found, and resets both', async ({ page }) => {
  await useScenario(page, visitor);
  await page.goto('/');
  await page.getByRole('searchbox').fill('glove');
  await page.getByRole('searchbox').press('Enter');
  await expect(page.getByRole('heading', { name: 'Results for “glove”' })).toBeVisible();
  await expect(products(page)).toHaveCount(2);
  await choose(page, 'Brand', 'Hollowpine');
  await expect(page.getByText('Nothing found')).toBeVisible();
  await page.getByRole('button', { name: 'Show all products' }).click();
  await expect(products(page)).toHaveCount(12);
  await expect(page.getByRole('searchbox')).toHaveValue('');
});

test('takes a brand that is gone and a page that never was as nothing', async ({ page }) => {
  await useScenario(page, visitor);
  await page.goto('/?brand=gone&sort=color&page=77');
  await expect(page.getByRole('heading', { name: 'All products' })).toBeVisible();
  await expect(page.getByText('Showing 13 to 18 of 18')).toBeVisible();
});

test('shows the products and the filters when the connection is back', async ({ page }) => {
  await useScenario(page, { fail: 'offline' });
  await page.goto('/');
  await expect(page.getByText('No connection to the server')).toBeVisible();
  await expect(page.getByRole('alert')).toHaveCount(1);
  await changeScenario(page, { fail: undefined });
  await page.getByRole('button', { name: 'Try again' }).click();
  await expect(products(page)).toHaveCount(12);
  await expect(page.getByRole('alert')).toHaveCount(0);
  await choose(page, 'Type', 'Hats');
  await expect(products(page)).toHaveCount(4);
});
