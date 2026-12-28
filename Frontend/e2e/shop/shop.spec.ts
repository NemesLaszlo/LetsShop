import { expect, test } from '@playwright/test';
import { basketLink, useScenario, visitor } from '../support/app';
import { testPages } from '../support/pages';

testPages([
  { name: 'shop-list', path: '/', heading: 'All products' },
  { name: 'shop-second-page', path: '/?page=2', heading: 'All products', scenario: visitor },
  { name: 'shop-search', path: '/?search=glove', heading: 'Results for “glove”' },
  { name: 'shop-nothing-found', path: '/?search=sled', heading: 'Results for “sled”' },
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
