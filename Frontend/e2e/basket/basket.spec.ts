import { expect, test } from '@playwright/test';
import {
  basketLink,
  changeScenario,
  customer,
  isPhone,
  useScenario,
  visitor,
} from '../support/app';
import { testPages } from '../support/pages';

const each = (quantity: number, ...ids: string[]) =>
  ids.map((productId) => ({ productId, quantity }));
/** More than there is, one that is sold out, and one that is not sold any more. */
const troubled = {
  user: 'anna',
  basket: [...each(5, 'p2'), ...each(1, 'p9', 'p12')],
  switchedOff: ['p9'],
};
const full = { user: 'anna', basket: each(2, 'p1', 'p4', 'p6', 'p11', 'p16') };

testPages([
  { name: 'basket', path: '/basket', heading: 'Basket' },
  { name: 'basket-empty', path: '/basket', heading: 'Basket', scenario: visitor },
  { name: 'basket-problems', path: '/basket', heading: 'Basket', scenario: troubled },
  // As it is seen first, without the part below the edge
  { name: 'basket-full', path: '/basket', heading: 'Basket', scenario: full, fixed: true },
]);

test('changes the quantity and removes', async ({ page }) => {
  await useScenario(page, customer);
  await page.goto('/basket');
  const summary = page.getByRole('region', { name: 'Summary' });
  await expect(summary).toContainText('$577.00');
  await page.getByRole('button', { name: 'More of Skein Mitten' }).click();
  await expect(summary).toContainText('$651.00');
  await expect(basketLink(page)).toHaveAccessibleName('Basket, 4 items');
  await page.getByRole('button', { name: 'Remove Longridge 158' }).click();
  await expect(summary).toContainText('$222.00');
  await page.reload();
  await expect(summary).toContainText('$222.00');
  await page.getByRole('button', { name: 'Remove Skein Mitten' }).click();
  await expect(page.getByText('Your basket is empty')).toBeVisible();
});

test('leads on only when everything in it can be ordered', async ({ page }) => {
  await useScenario(page, troubled);
  await page.goto('/basket');
  const summary = page.getByRole('region', { name: 'Summary' });
  await expect(page.getByText('Only 3 in stock')).toBeVisible();
  await expect(summary.getByRole('button', { name: 'Checkout' })).toBeDisabled();
  await page.getByRole('button', { name: 'Fewer of Evenfall 154' }).click();
  await expect(page.getByText('Only 3 in stock')).toHaveCount(0);
  await expect(page.getByText('$1,167.00').first()).toBeVisible();
  await page.getByRole('button', { name: 'Remove Slush Low' }).click();
  await expect(page.getByRole('heading', { level: 1 })).toBeFocused();
  await page.getByRole('button', { name: 'Remove Rime Liner' }).click();
  await expect(summary.getByRole('link', { name: 'Checkout' })).toBeVisible();
});

test('keeps the way on at the lower edge of a phone, and messages above it', async ({ page }) => {
  test.skip(!isPhone(), 'Only a phone has the bar.');
  await useScenario(page, full);
  await page.goto('/basket');
  const checkout = page.getByRole('link', { name: 'Checkout' });
  await expect(checkout).toBeInViewport({ ratio: 1 });
  await changeScenario(page, { fail: 'server' });
  await page.getByRole('button', { name: 'More of Longridge 158' }).click();
  await expect(page.getByRole('button', { name: 'Close' })).toBeVisible();
  await checkout.click();
  await expect(page).toHaveURL(/checkout/);
});
