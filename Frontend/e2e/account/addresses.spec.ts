import { expect, test } from '@playwright/test';
import { customer, useScenario } from '../support/app';

test('the account page has a place for the addresses', async ({ page }) => {
  await useScenario(page, customer);
  await page.goto('/account');
  await expect(page.getByRole('heading', { level: 2, name: 'Addresses' })).toBeVisible();
});
