import { expect, Page, test } from '@playwright/test';
import {
  changeScenario,
  collectErrors,
  customer,
  isPhone,
  isWide,
  useScenario,
} from '../support/app';
import { expectReachableWithKeyboard } from '../support/checks';
import { testPages } from '../support/pages';
import { cards, standInForStripe, triesAtStripe } from '../support/stripe';
import { orderStates, placeOrder } from './steps';

const withStripe = { ...customer, payments: 'Stripe' } as const;
const cardField = (page: Page) => page.getByLabel('Card number');
/** Not by its name, because that is "Please wait" while it works. */
const payButton = (page: Page) => page.locator('app-submit-button button');
const paid = (page: Page) => page.getByText('It is paid');

async function pay(page: Page, card: string): Promise<void> {
  await cardField(page).fill(card);
  await payButton(page).click();
}

testPages([
  { name: 'checkout-payment', path: '/checkout/payment/o1', heading: 'Payment' },
  {
    name: 'checkout-payment-card',
    path: '/checkout/payment/o1',
    heading: 'Payment',
    scenario: withStripe,
    before: standInForStripe,
    open: async (page) => {
      await pay(page, cards.declined);
      await expect(page.getByText('Your card was declined.')).toBeVisible();
    },
  },
  {
    name: 'checkout-payment-unchecked',
    path: '/checkout/payment/o1',
    heading: 'Payment',
    scenario: withStripe,
    before: standInForStripe,
    open: async (page) => {
      await cardField(page).fill(cards.works);
      await changeScenario(page, { fail: 'offline' });
      await payButton(page).click();
      await expect(page.getByText('Your payment was sent')).toBeVisible();
    },
  },
  {
    name: 'checkout-payment-at-the-bank',
    path: '/checkout/payment/o1',
    heading: 'Payment',
    scenario: withStripe,
    before: standInForStripe,
    open: async (page) => {
      await pay(page, cards.slow);
      await expect(page.getByText('Your bank is still working on the payment.')).toBeVisible();
    },
  },
]);

test('loads the script of Stripe at the payment and on no page before it', async ({ page }) => {
  const errors = collectErrors(page);
  const { requests } = await standInForStripe(page);
  await useScenario(page, withStripe);
  for (const path of ['/', '/products/p1', '/basket', '/checkout', '/orders', '/orders/o2']) {
    await page.goto(path);
    await expect(page.getByRole('heading', { level: 1 })).toBeVisible();
    await page.waitForLoadState('networkidle');
  }
  expect(requests).toEqual([]);

  await page.goto('/checkout/payment/o1');
  await expect(cardField(page)).toBeVisible();
  expect(requests).toHaveLength(1);
  expect(errors).toEqual([]);
});

test('says when the script of Stripe is blocked, and tries again', async ({ page }) => {
  await useScenario(page, withStripe);
  await page.route('https://js.stripe.com/**', (route) => route.abort());
  await page.goto('/checkout/payment/o1');
  await expect(page.getByText('The payment form could not be loaded.')).toBeVisible();
  await page.unroute('https://js.stripe.com/**');
  await standInForStripe(page);
  await page.getByRole('button', { name: 'Try again' }).click();
  await expect(cardField(page)).toBeVisible();
});

test.describe('with the stand-in for Stripe', () => {
  test.beforeEach(async ({ page }) => {
    await standInForStripe(page);
    await useScenario(page, withStripe);
  });

  test('pays a new order once, also with two clicks', async ({ page }) => {
    await placeOrder(page);
    await expect(page.getByText('This shop is in test mode')).toBeVisible();
    await cardField(page).fill(cards.works);
    await payButton(page).dblclick();
    await expect(paid(page)).toBeVisible();
    await expect(page).toHaveURL(/\/orders\/.+/);
    expect(Object.values(await triesAtStripe(page))).toEqual([1]);
    expect((await orderStates(page)).slice(0, 3)).toEqual(['Paid', 'Canceled', 'Paid']);
  });

  test('says why a card was declined, and takes another one', async ({ page }) => {
    await page.goto('/checkout/payment/o1');
    await payButton(page).click();
    await expect(payButton(page)).toBeEnabled();
    await pay(page, cards.declined);
    await expect(page.getByRole('alert').getByText('Your card was declined.')).toBeVisible();
    await page.reload();
    await expect(page.getByText('The last try failed: Your card was declined.')).toBeVisible();
    await pay(page, cards.works);
    await expect(paid(page)).toBeVisible();
    expect(await triesAtStripe(page)).toEqual({ demo_o1: 2 });
  });

  test('waits for the approval, and nothing else can be pressed meanwhile', async ({ page }) => {
    await page.goto('/checkout/payment/o1');
    await pay(page, cards.approval);
    await expect(page.getByRole('button', { name: 'Approve the payment' })).toBeVisible();
    await expect(page.getByRole('button', { name: 'Back to the basket' })).toBeDisabled();
    await expect(payButton(page)).toBeDisabled();
    await expect(payButton(page)).toHaveAccessibleName('Please wait');
    await page.getByRole('button', { name: 'Approve the payment' }).click();
    await expect(paid(page)).toBeVisible();
  });

  test('says "paid" only after the server did', async ({ page }) => {
    await page.goto('/checkout/payment/o1');
    await cardField(page).fill(cards.works);
    await changeScenario(page, { fail: 'server' });
    await payButton(page).click();
    await expect(page.getByText('Please do not pay again.')).toBeVisible();
    await expect(paid(page)).toHaveCount(0);
    await expect(payButton(page)).toBeHidden();
    await page.getByRole('button', { name: 'Check again' }).click();
    await expect(page.getByRole('button', { name: 'Check again' })).toBeEnabled();
    await expect(payButton(page)).toBeHidden();
    await changeScenario(page, { fail: undefined });
    await page.getByRole('button', { name: 'Check again' }).click();
    await expect(paid(page)).toBeVisible();
  });

  test('finds out what happened when the answer of Stripe is lost', async ({ page }) => {
    await page.goto('/checkout/payment/o1');
    await pay(page, cards.lost);
    await expect(paid(page)).toBeVisible();
    expect(await triesAtStripe(page)).toEqual({ demo_o1: 1 });
  });

  test('a reload after paying shows the paid order and no form', async ({ page }) => {
    await page.goto('/checkout/payment/o1');
    await cardField(page).fill(cards.works);
    await changeScenario(page, { fail: 'offline' });
    await payButton(page).click();
    await expect(page.getByText('Please do not pay again.')).toBeVisible();
    await changeScenario(page, { fail: undefined });
    await page.reload();
    await expect(page).toHaveURL('/orders/o1');
    await expect(paid(page)).toBeVisible();
    expect(await triesAtStripe(page)).toEqual({ demo_o1: 1 });
  });

  test('leaving during the payment does not stop it, and nobody pays twice', async ({ page }) => {
    await page.goto('/checkout/payment/o1');
    await pay(page, cards.approval);
    await page.getByRole('link', { name: /^Basket, / }).click();
    await expect(page).toHaveURL('/basket');
    await page.getByRole('button', { name: 'Approve the payment' }).click();
    await page.goBack();
    await expect(paid(page)).toBeVisible();
    expect(await triesAtStripe(page)).toEqual({ demo_o1: 1 });
  });

  test('comes back from a bank, and the address keeps no secret', async ({ page }) => {
    await page.goto('/checkout/payment/o1');
    await pay(page, cards.bank);
    await expect(paid(page)).toBeVisible();
    await expect(page).toHaveURL('/orders/o1');
  });

  test('says where the money is when it arrived after the order was canceled', async ({ page }) => {
    await page.addInitScript(() => {
      const late = { demo_o5: { status: 'succeeded', tries: 1 } };
      sessionStorage['letsshop.demo.stripe'] ??= JSON.stringify(late);
    });
    await page.goto('/orders/o5?payment_intent=pi_1&redirect_status=succeeded');
    await expect(page.getByText('so you get your money back')).toBeVisible();
    await expect(page.getByText('On its way')).toBeVisible();
    await expect(paid(page)).toHaveCount(0);
  });

  test('does not believe the address when the bank said no', async ({ page }) => {
    await page.goto('/checkout/payment/o1');
    await pay(page, cards.bankDeclined);
    await expect(page.getByText('Your bank declined the payment.')).toBeVisible();
    await expect(page).toHaveURL('/orders/o1');
    await expect(paid(page)).toHaveCount(0);
    await pay(page, cards.works);
    await expect(paid(page)).toBeVisible();
  });

  test('the card and the button can be used while the keyboard is open', async ({ page }) => {
    test.skip(!isPhone() && !isWide(), 'The tablet has more room than the turned one.');
    await page.goto('/checkout/payment/o1');
    await expect(payButton(page)).toBeEnabled();
    const field = page.locator('app-stripe-payment form');
    await expect(field).toBeVisible();
    await expectReachableWithKeyboard(page, cardField(page), payButton(page));
  });
});
