import { expect, test } from '@playwright/test';
import { customer, useScenario, visitor } from '../support/app';
import { testPages } from '../support/pages';

testPages([
  { name: 'orders', path: '/orders', heading: 'Orders' },
  {
    name: 'orders-empty',
    path: '/orders',
    heading: 'Orders',
    scenario: { ...customer, empty: true },
  },
  { name: 'orders-order', path: '/orders/o1', heading: 'Order' },
]);

test('opens an order by a tap anywhere on its row, and leads back', async ({ page }) => {
  await useScenario(page, customer);
  await page.goto('/orders');
  const row = page.getByRole('row', { name: /100026/ });
  const box = (await row.boundingBox())!;
  await row.click({ position: { x: box.width / 2, y: box.height - 8 } });
  await expect(page).toHaveURL('/orders/o2');
  await page
    .getByRole('navigation', { name: 'Breadcrumbs' })
    .getByRole('link', { name: 'Orders' })
    .click();
  await expect(page).toHaveURL('/orders');
});

test('returns to the page of a link in an email after the login', async ({ page }) => {
  await useScenario(page, visitor);
  await page.goto('/orders/o2');
  await expect(page).toHaveURL('/login?returnUrl=%2Forders%2Fo2');
  await page.getByLabel('User name').fill('anna');
  await page.getByLabel('Password', { exact: true }).fill('something');
  await page.getByRole('button', { name: 'Sign in', exact: true }).click();
  await expect(page).toHaveURL('/orders/o2');
});
