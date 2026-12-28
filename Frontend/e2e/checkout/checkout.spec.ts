import { expect, Page, test } from '@playwright/test';
import {
  basketLink,
  changeScenario,
  customer,
  isPhone,
  isWide,
  useScenario,
  visitor,
} from '../support/app';
import { expectReachableWithKeyboard } from '../support/checks';
import { testPages } from '../support/pages';
import { goToReview, orderStates, placeOrder } from './steps';

const withoutAddress = { ...customer, addresses: 0 };
/** Anna has one unpaid order from before, which a new one replaces. */
const before = ['Waiting for payment', 'Paid', 'Shipped', 'Delivered', 'Canceled', 'Paid back'];

testPages([
  { name: 'checkout-address', path: '/checkout', heading: 'Address' },
  {
    name: 'checkout-address-new',
    path: '/checkout',
    heading: 'Address',
    scenario: withoutAddress,
    open: async (page) => {
      await page.getByRole('button', { name: 'Continue to delivery' }).click();
      await expect(page.getByText('Enter the city.')).toBeVisible();
    },
  },
  {
    name: 'checkout-delivery',
    path: '/checkout',
    heading: 'Address',
    open: async (page) => {
      await page.getByRole('button', { name: 'Continue to delivery' }).click();
      await page.getByRole('radio', { name: /^Standard/ }).check();
    },
  },
  { name: 'checkout-review', path: '/checkout', heading: 'Address', open: goToReview },
  {
    name: 'checkout-no-delivery',
    path: '/checkout',
    heading: 'Address',
    scenario: { ...customer, empty: true },
    open: async (page) => {
      await fillAddress(page);
      await page.getByRole('button', { name: 'Continue to delivery' }).click();
      await expect(page.getByText('The shop cannot deliver yet')).toBeVisible();
    },
  },
  {
    name: 'checkout-no-payments',
    path: '/checkout',
    heading: 'Checkout',
    scenario: { ...customer, payments: 'NotConfigured' },
  },
  {
    name: 'checkout-empty-basket',
    path: '/checkout',
    heading: 'Checkout',
    scenario: { ...customer, basket: [] },
  },
]);

async function fillAddress(page: Page): Promise<void> {
  await page.getByLabel('First name').fill('Mei');
  await page.getByLabel('Last name').fill('Sample');
  await page.getByLabel('Street and number').fill('5 Hill Street');
  await page.getByLabel('City').fill('Burlington');
  await page.getByLabel('ZIP or postal code').fill('05401');
}

test('asks a visitor to sign in first', async ({ page }) => {
  await useScenario(page, visitor);
  await page.goto('/checkout');
  await expect(page).toHaveURL('/login?returnUrl=%2Fcheckout%2Faddress');
});

test('orders for another email address, and pays', async ({ page }) => {
  await useScenario(page, customer);
  await page.goto('/checkout');
  await expect(page.getByLabel('Email')).toHaveValue('anna@example.com');
  await page.getByLabel('Email').fill('else@example.com');
  await goToReview(page);
  await expect(page.locator('app-review-step')).toContainText('else@example.com');
  await expect(page.locator('main')).toContainText('$582.00');
  await page.getByRole('button', { name: 'Place order and pay' }).click();

  await expect(page.getByRole('heading', { level: 1, name: 'Payment' })).toBeVisible();
  await expect(basketLink(page)).toHaveAccessibleName(/empty|0 items/);
  await page.getByRole('button', { name: 'Pay $582.00 (demo)' }).click();
  await expect(page).toHaveURL(/\/orders\/.+/);
  await expect(page.getByText('It is paid')).toBeVisible();
  await expect(page.getByText('else@example.com')).toBeVisible();
  await expect(page.getByText('No money moved.')).toBeVisible();
});

test('places one order for two clicks', async ({ page }) => {
  await useScenario(page, customer);
  await page.goto('/checkout');
  await goToReview(page);
  await page.getByRole('button', { name: 'Place order and pay' }).dblclick();
  await expect(page).toHaveURL(/\/checkout\/payment\/.+/);
  expect(await orderStates(page)).toEqual(['Waiting for payment', 'Canceled', ...before.slice(1)]);
});

test('sends the same order again after a lost connection', async ({ page }) => {
  await useScenario(page, customer);
  await page.goto('/checkout');
  await goToReview(page);
  await changeScenario(page, { fail: 'offline' });
  await page.getByRole('button', { name: 'Place order and pay' }).click();
  await expect(page.getByText('The server cannot be reached.')).toBeVisible();
  await changeScenario(page, { fail: undefined });
  await page.getByRole('button', { name: 'Place order and pay' }).click();
  await expect(page).toHaveURL(/\/checkout\/payment\/.+/);
});

test('keeps the steps after a reload, and what is typed', async ({ page }) => {
  await useScenario(page, withoutAddress);
  await page.goto('/checkout');
  await fillAddress(page);
  await page.reload();
  await expect(page.getByLabel('City')).toHaveValue('Burlington');
  await goToReview(page);
  await page.reload();
  await expect(page.locator('app-review-step')).toContainText('Burlington, 05401');
  await page.getByRole('link', { name: 'Change the delivery' }).click();
  await expect(page.getByRole('radio', { name: /^Standard/ })).toBeChecked();
  await page.goBack();
  await expect(page).toHaveURL('/checkout/review');
});

test('opens no step before the ones above it are answered', async ({ page }) => {
  await useScenario(page, customer);
  await page.goto('/checkout/review');
  await expect(page).toHaveURL('/checkout/address');
  await page.getByRole('button', { name: 'Continue to delivery' }).click();
  await page.getByRole('button', { name: 'Continue to review' }).click();
  await expect(page.getByText('Choose how the order should arrive.')).toBeVisible();
  await page.getByRole('radio', { name: /^Economy/ }).check();
  await expect(page.locator('main')).toContainText('$579.00');
  await page.goto('/checkout/anything');
  await expect(page).toHaveURL('/checkout/address');
});

test('goes back from the payment and orders again', async ({ page }) => {
  await useScenario(page, customer);
  await placeOrder(page);
  const first = page.url();
  await page.reload();
  await expect(page).toHaveURL(first);
  await page.getByRole('button', { name: 'Back to the basket' }).click();
  await expect(page).toHaveURL('/basket');
  await expect(basketLink(page)).toHaveAccessibleName('Basket, 3 items');

  await placeOrder(page);
  expect(page.url()).not.toBe(first);
  await page.getByRole('button', { name: /^Pay / }).click();
  await expect(page.getByText('It is paid')).toBeVisible();
  const states = ['Paid', 'Canceled', 'Canceled', ...before.slice(1)];
  expect(await orderStates(page)).toEqual(states);
});

test('leads to the orders when the browser goes back after ordering', async ({ page }) => {
  await useScenario(page, customer);
  await placeOrder(page);
  await expect(page.getByRole('heading', { level: 1, name: 'Payment' })).toBeVisible();
  await page.goBack();
  await expect(page.getByText('Your basket is empty')).toBeVisible();
  await page.getByRole('main').getByRole('link', { name: 'Your orders' }).click();
  await page.getByRole('link', { name: '100028' }).click();
  await expect(page.getByRole('button', { name: /^Pay / })).toBeVisible();
});

test('leads back to a basket that cannot be ordered', async ({ page }) => {
  const last = { ...customer, basket: [{ productId: 'p2', quantity: 5 }] };
  await useScenario(page, last);
  await page.goto('/checkout');
  await expect(page.getByText('Your basket needs a look')).toBeVisible();
  await page.getByRole('link', { name: 'Go to the basket' }).click();
  await expect(page.getByText('Only 3 in stock')).toBeVisible();
});

test('saves a new address once, and offers it the next time', async ({ page }) => {
  await useScenario(page, withoutAddress);
  await page.goto('/checkout');
  await fillAddress(page);
  await page.getByRole('checkbox', { name: 'Save this address' }).check();
  await goToReview(page);
  await page.getByRole('button', { name: 'Place order and pay' }).click();
  await page.getByRole('button', { name: 'Back to the basket' }).click();
  await expect(page).toHaveURL('/basket');
  await placeOrder(page);
  await page.goto('/account');
  await expect(page.getByText('5 Hill Street')).toHaveCount(1);
});

test('does not offer to save an address when there are ten', async ({ page }) => {
  await useScenario(page, { ...customer, addresses: 10 });
  await page.goto('/checkout');
  await page.getByRole('radio', { name: 'Another address' }).check();
  await expect(page.getByLabel('Street and number')).toBeVisible();
  await expect(page.getByRole('checkbox')).toHaveCount(0);
});

test('forgets the steps when somebody signs out', async ({ page }) => {
  await useScenario(page, customer);
  await page.goto('/checkout');
  await page.getByLabel('Email').fill('else@example.com');
  await page.getByRole('button', { name: isPhone() ? 'Open the menu' : /^Menu of / }).click();
  await page.getByRole(isPhone() ? 'button' : 'menuitem', { name: 'Sign out' }).click();
  await expect(page).toHaveURL('/');
  const kept = await page.evaluate(() => JSON.stringify(sessionStorage));
  expect(kept).not.toContain('else@example.com');
});

test('shows the total on a phone before the steps, and all of it when asked', async ({ page }) => {
  test.skip(!isPhone(), 'Only a phone folds it.');
  await useScenario(page, customer);
  await page.goto('/checkout');
  await expect(page.getByText('Step 1 of 4')).toBeVisible();
  const total = page.getByRole('button', { name: 'Total without delivery $577.00' });
  await expect(page.getByText('Longridge 158')).toBeHidden();
  await total.click();
  await expect(page.getByText('Longridge 158')).toBeVisible();
});

test('the fields and buttons can be used while the keyboard is open', async ({ page }) => {
  test.slow();
  test.skip(!isPhone() && !isWide(), 'The tablet has more room than the turned one.');
  await useScenario(page, withoutAddress);
  await page.goto('/checkout');
  const next = page.getByRole('button', { name: 'Continue to delivery' });
  for (const label of [
    'Email',
    'First name',
    'Last name',
    'Street and number',
    'Apartment or floor (optional)',
    'City',
    'State or region (optional)',
    'ZIP or postal code',
  ]) {
    await expectReachableWithKeyboard(page, page.getByLabel(label), next);
  }
  await fillAddress(page);
  await goToReview(page);
  const order = page.getByRole('button', { name: 'Place order and pay' });
  await expectReachableWithKeyboard(page, order, order);
});
