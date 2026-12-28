import { expect, test } from '@playwright/test';
import { customer, isWide, isPhone, useScenario } from '../support/app';
import { expectReachableWithKeyboard } from '../support/checks';
import { testPages } from '../support/pages';

testPages([
  {
    name: 'account-address',
    path: '/account',
    heading: 'Your account',
    open: async (page) => {
      await page.getByRole('button', { name: 'Change 12 Harbor Street' }).click();
      await expect(page.getByRole('dialog')).toBeVisible();
    },
    fixed: true,
  },
  {
    name: 'account-ten-addresses',
    path: '/account',
    heading: 'Your account',
    scenario: { ...customer, addresses: 10 },
  },
]);

test('adds, changes and deletes an address', async ({ page }) => {
  await useScenario(page, { ...customer, addresses: 0 });
  await page.goto('/account');
  await expect(page.getByText('You have not saved an address yet.')).toBeVisible();
  await page.getByRole('button', { name: 'Add an address' }).click();
  const dialog = page.getByRole('dialog');
  await dialog.getByLabel('First name').fill('Anna');
  await dialog.getByLabel('Last name').fill('Example');
  await dialog.getByLabel('Street and number').fill('8 Pine Lane');
  await dialog.getByLabel('City').fill('Halifax');
  await dialog.getByRole('button', { name: 'Save' }).click();
  await expect(dialog.getByText('Enter the ZIP or postal code.')).toBeVisible();
  await dialog.getByLabel('ZIP or postal code').fill('B3H 0A1');
  await dialog.getByLabel('Country').click();
  await page.getByRole('option', { name: 'Canada' }).click();
  await dialog.getByRole('button', { name: 'Save' }).click();
  await expect(page.getByText('Halifax, B3H 0A1')).toBeVisible();

  await page.getByRole('button', { name: 'Change 8 Pine Lane' }).click();
  await dialog.getByLabel('City').fill('Truro');
  await dialog.getByRole('checkbox', { name: 'Offer this one first' }).check();
  await dialog.getByRole('button', { name: 'Save' }).click();
  await expect(page.getByText('Truro, B3H 0A1')).toBeVisible();
  await expect(page.getByText('Offered first at checkout')).toBeVisible();

  await page.getByRole('button', { name: 'Delete 8 Pine Lane' }).click();
  await page.getByRole('button', { name: 'Delete address' }).click();
  await expect(page.getByText('You have not saved an address yet.')).toBeVisible();
  await expect(page.getByRole('heading', { level: 1 })).toBeFocused();
});

test('says when there is no room for another address', async ({ page }) => {
  await useScenario(page, { ...customer, addresses: 10 });
  await page.goto('/account');
  await expect(page.getByText('You can save up to 10 addresses.')).toBeVisible();
  await expect(page.getByRole('button', { name: 'Add an address' })).toHaveCount(0);
});

test('the last field can be used while the keyboard is open', async ({ page }) => {
  test.skip(!isPhone() && !isWide(), 'The tablet has more room than the turned one.');
  await useScenario(page, customer);
  await page.goto('/account');
  await page.getByRole('button', { name: 'Add an address' }).click();
  const dialog = page.getByRole('dialog');
  await expectReachableWithKeyboard(
    page,
    dialog.getByLabel('ZIP or postal code'),
    dialog.getByRole('button', { name: 'Save' }),
  );
});
