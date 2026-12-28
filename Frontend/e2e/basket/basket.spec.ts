import { expect, test } from '@playwright/test';
import { basketLink, customer, useScenario, visitor } from '../support/app';
import { testPages } from '../support/pages';

testPages([
  { name: 'basket', path: '/basket', heading: 'Basket' },
  { name: 'basket-empty', path: '/basket', heading: 'Basket', scenario: visitor },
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
