import { expect, test } from '@playwright/test';
import { collectErrors, customer, useScenario, visitor } from '../support/app';
import { testPages } from '../support/pages';
import { standInForStripe } from '../support/stripe';

testPages([
  { name: 'checkout', path: '/checkout', heading: 'Checkout' },
  { name: 'checkout-payment', path: '/checkout/payment/o1', heading: 'Payment' },
]);

test('asks a visitor to sign in first', async ({ page }) => {
  await useScenario(page, visitor);
  await page.goto('/checkout');
  await expect(page).toHaveURL('/login?returnUrl=%2Fcheckout');
});

test('loads the script of Stripe at the payment and on no page before it', async ({ page }) => {
  const errors = collectErrors(page);
  const { requests } = await standInForStripe(page);
  await useScenario(page, { ...customer, payments: 'Stripe' });
  for (const path of ['/', '/products/p1', '/basket', '/checkout', '/orders']) {
    await page.goto(path);
    await expect(page.getByRole('heading', { level: 1 })).toBeVisible();
    await page.waitForLoadState('networkidle');
  }
  expect(requests).toEqual([]);

  await page.goto('/checkout/payment/o1');
  await expect(page.getByText('The payment form follows.')).toBeVisible();
  expect(requests).toHaveLength(1);
  expect(await page.evaluate(() => 'Stripe' in window)).toBe(true);
  expect(errors).toEqual([]);
});

test('says when the script of Stripe is blocked, and tries again', async ({ page }) => {
  await useScenario(page, { ...customer, payments: 'Stripe' });
  await page.route('https://js.stripe.com/**', (route) => route.abort());
  await page.goto('/checkout/payment/o1');
  await expect(page.getByText('The payment form could not be loaded.')).toBeVisible();
  await page.unroute('https://js.stripe.com/**');
  await standInForStripe(page);
  await page.getByRole('button', { name: 'Try again' }).click();
  await expect(page.getByText('The payment form follows.')).toBeVisible();
});
