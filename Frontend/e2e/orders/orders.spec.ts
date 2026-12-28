import { expect, test } from '@playwright/test';
import { changeScenario, customer, useScenario, visitor } from '../support/app';
import { testPages } from '../support/pages';

testPages([
  { name: 'orders', path: '/orders', heading: 'Orders' },
  {
    name: 'orders-empty',
    path: '/orders',
    heading: 'Orders',
    scenario: { ...customer, empty: true },
  },
  { name: 'orders-unpaid', path: '/orders/o1', heading: 'Order 100027' },
  { name: 'orders-shipped', path: '/orders/o3', heading: 'Order 100025' },
  { name: 'orders-canceled', path: '/orders/o5', heading: 'Order 100023' },
  { name: 'orders-paid-back', path: '/orders/o6', heading: 'Order 100022' },
]);

test('opens an order by a tap anywhere on its row, and leads back', async ({ page }) => {
  await useScenario(page, customer);
  await page.goto('/orders');
  const row = page.getByRole('row', { name: /100026/ });
  const box = (await row.boundingBox())!;
  await row.click({ position: { x: box.width / 2, y: box.height - 8 } });
  await expect(page).toHaveURL('/orders/o2');
  await expect(page).toHaveTitle('Order 100026 · LetsShop');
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

test('gives the secret of a payment to no other page', async ({ page }) => {
  await useScenario(page, visitor);
  await page.goto('/orders/o1?payment_intent=pi_1&payment_intent_client_secret=s_1');
  await expect(page).toHaveURL('/login?returnUrl=%2Forders%2Fo1%3Fpayment_intent%3Dpi_1');
});

test('cancels an unpaid order after asking, and orders it again', async ({ page }) => {
  await useScenario(page, { ...customer, basket: [] });
  await page.goto('/orders/o1');
  await page.getByRole('button', { name: 'Cancel order' }).click();
  await page.getByRole('button', { name: 'Keep order' }).click();
  await expect(page.getByRole('button', { name: /^Pay / })).toBeVisible();
  await page.getByRole('button', { name: 'Cancel order' }).click();
  await page.getByRole('alertdialog').getByRole('button', { name: 'Cancel order' }).click();
  await expect(page.getByText('This order was canceled.')).toBeVisible();
  await page.getByRole('button', { name: 'Order again' }).click();
  await expect(page).toHaveURL('/basket');
  await expect(page.getByRole('region', { name: 'Summary' })).toBeVisible();
});

test('pays from the page of the order, also after a declined try', async ({ page }) => {
  await useScenario(page, customer);
  await page.goto('/orders/o1');
  await page.getByRole('button', { name: 'Decline (demo)' }).click();
  await expect(page.getByText('Your card was declined.')).toBeVisible();
  await page.getByRole('button', { name: /^Pay / }).dblclick();
  await expect(page.getByText('It is paid')).toBeVisible();
});

test('says that an order does not exist, and tries again without a connection', async ({
  page,
}) => {
  await useScenario(page, customer);
  await page.goto('/orders/nothing');
  await expect(page.getByText('This order does not exist.')).toBeVisible();
  await page.goto('/orders');
  await expect(page.getByRole('link', { name: '100026' })).toBeVisible();
  await changeScenario(page, { fail: 'offline' });
  await page.getByRole('link', { name: '100026' }).click();
  await expect(page.getByText('No connection to the server')).toBeVisible();
  await changeScenario(page, { fail: undefined });
  await page.getByRole('button', { name: 'Try again' }).click();
  await expect(page.getByRole('heading', { name: 'Order 100026' })).toBeVisible();
});
