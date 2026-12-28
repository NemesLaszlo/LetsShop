import { readFile } from 'node:fs/promises';
import { expect, test } from '@playwright/test';
import { basketLink, collectErrors, customer, useScenario, visitor } from '../support/app';
import { expectReachableWithKeyboard } from '../support/checks';
import { testPages } from '../support/pages';

testPages([
  { name: 'account-login', path: '/login', heading: 'Sign in', scenario: visitor },
  { name: 'account-register', path: '/register', heading: 'Create an account', scenario: visitor },
  {
    name: 'account-setup',
    path: '/login',
    heading: 'Set up LetsShop',
    scenario: { options: { setupNeeded: true } },
  },
  {
    name: 'account-forgot-password',
    path: '/forgot-password',
    heading: 'Forgot your password?',
    scenario: visitor,
  },
  {
    name: 'account-reset-password',
    path: '/reset-password',
    heading: 'Choose a new password',
    scenario: visitor,
  },
  { name: 'account-confirm-email', path: '/confirm-email', heading: 'Confirm your email' },
  { name: 'account', path: '/account', heading: 'Your account' },
  {
    name: 'account-form-errors',
    path: '/register',
    heading: 'Create an account',
    scenario: visitor,
    open: (page) => page.getByRole('button', { name: 'Create account' }).click(),
  },
  {
    name: 'account-delete',
    path: '/account',
    heading: 'Your account',
    open: (page) => page.getByRole('button', { name: 'Delete account' }).click(),
    fixed: true,
  },
]);

test('says when the password is wrong, and signs in with the right one', async ({ page }) => {
  const errors = collectErrors(page);
  await useScenario(page, visitor);
  await page.goto('/login');
  await page.getByLabel('User name').fill('anna');
  await page.getByLabel('Password', { exact: true }).fill('wrong');
  await page.getByRole('button', { name: 'Sign in', exact: true }).click();
  await expect(page.getByRole('alert')).toContainText('password is wrong');
  await page.getByLabel('Password', { exact: true }).fill('something else');
  await page.getByRole('button', { name: 'Sign in', exact: true }).click();
  await expect(page).toHaveURL('/');
  expect(errors).toEqual([]);
});

test('shows only the ways to sign in that the server offers', async ({ page }) => {
  await useScenario(page, { options: { methods: ['local', 'google'], registrationOpen: false } });
  await page.goto('/login');
  await expect(page.getByRole('button', { name: 'Sign in with Google' })).toBeVisible();
  await expect(page.getByLabel('User name')).toBeVisible();
  await expect(page.getByRole('button', { name: 'Sign in with Microsoft' })).toHaveCount(0);
  await expect(page.getByRole('link', { name: 'Create an account' })).toHaveCount(0);
});

test('comes back from a provider to the page that was asked for', async ({ page }) => {
  await useScenario(page, visitor);
  await page.goto('/orders');
  await page.getByRole('button', { name: 'Sign in with Google' }).click();
  await expect(page).toHaveURL('/orders');
});

test('registers, after the errors are corrected', async ({ page }) => {
  await useScenario(page, visitor);
  await page.goto('/register');
  await page.getByRole('button', { name: 'Create account' }).click();
  await expect(page.getByText('Enter a user name.')).toBeVisible();
  await expect(page.getByLabel('User name')).toBeFocused();
  await page.getByLabel('User name').fill('anna');
  await page.getByLabel('Email').fill('new@example.com');
  await page.getByLabel('Password', { exact: true }).fill('long enough');
  await page.getByRole('button', { name: 'Create account' }).click();
  await expect(page.getByText('This user name is taken.')).toBeVisible();
  await page.getByLabel('User name').fill('somebody');
  await page.getByRole('button', { name: 'Create account' }).click();
  await expect(page).toHaveURL('/');
});

test('the first administrator is created before anybody can register', async ({ page }) => {
  await useScenario(page, { options: { setupNeeded: true } });
  await page.goto('/register');
  await expect(page).toHaveURL('/login');
  await expect(page.getByRole('heading', { level: 1, name: 'Set up LetsShop' })).toBeVisible();
  await expect(page.getByRole('button', { name: 'Google' })).toHaveCount(0);
  await page.getByLabel('User name').fill('mark');
  await page.getByLabel('Email').fill('mark@example.com');
  await page.getByLabel('Password', { exact: true }).fill('long enough');
  await page.getByLabel('Repeat password').fill('something else');
  await page.getByRole('button', { name: 'Create administrator' }).click();
  await expect(page.getByText('The passwords are not the same.')).toBeVisible();
  await page.getByLabel('Repeat password').fill('long enough');
  await page.getByRole('button', { name: 'Create administrator' }).click();
  await expect(page).toHaveURL('/');
  await page.goto('/admin');
  await expect(page.getByRole('heading', { level: 1, name: 'Overview' })).toBeVisible();
});

test('downloads what the shop knows about the customer', async ({ page }) => {
  const errors = collectErrors(page);
  await useScenario(page, customer);
  await page.goto('/account');
  const [download] = await Promise.all([
    page.waitForEvent('download'),
    page.getByRole('button', { name: 'Download my data' }).click(),
  ]);
  expect(download.suggestedFilename()).toBe('my-data.json');
  expect(await download.failure()).toBeNull();
  const data = JSON.parse(await readFile(await download.path(), 'utf8'));
  expect(data.profile.userName).toBe('anna');
  expect(data.orders.length).toBeGreaterThan(0);
  expect(errors).toEqual([]);
});

test('deletes the own account after the password', async ({ page }) => {
  await useScenario(page, customer);
  await page.goto('/account');
  await page.getByRole('button', { name: 'Delete account' }).click();
  const dialog = page.getByRole('dialog', { name: 'Delete your account?' });
  const confirm = dialog.getByRole('button', { name: 'Delete account' });
  await confirm.click();
  await expect(dialog.getByText('Enter your password.')).toBeVisible();
  await dialog.getByLabel('Password', { exact: true }).fill('wrong');
  await confirm.click();
  await expect(dialog.getByText('This password is wrong.')).toBeVisible();
  await dialog.getByLabel('Password', { exact: true }).fill('the right one');
  // Both in one task, as on a slow computer: Escape must not close the question while the account is deleted.
  await confirm.evaluate((button: HTMLElement) => {
    button.click();
    const escape = { key: 'Escape', keyCode: 27, bubbles: true };
    document.body.dispatchEvent(new KeyboardEvent('keydown', escape));
  });
  await expect(page).toHaveURL('/');
  await expect(page.getByText('Your account was deleted')).toBeVisible();
  await page.goto('/account');
  await expect(page).toHaveURL(/\/login/);
});

for (const [password, says] of [
  ['the right one', 'Your account was deleted'],
  ['wrong', 'This password is wrong.'],
]) {
  test(`"${says}" is said also after the back button`, async ({ page }) => {
    await useScenario(page, customer);
    await page.goto('/account');
    await basketLink(page).click();
    await expect(page.getByRole('heading', { level: 1, name: 'Basket' })).toBeVisible();
    await page.goBack();
    await page.getByRole('button', { name: 'Delete account' }).click();
    const dialog = page.getByRole('dialog', { name: 'Delete your account?' });
    await dialog.getByLabel('Password', { exact: true }).fill(password);
    // Forward is the same for the page as back, and leads to another page of the shop here.
    await dialog.getByRole('button', { name: 'Delete account' }).evaluate((button: HTMLElement) => {
      button.click();
      history.forward();
    });
    await expect(page.getByText(says)).toBeVisible();
  });
}

test('the forms can be used while the keyboard is open', async ({ page }) => {
  await useScenario(page, visitor);
  await page.goto('/register');
  await expectReachableWithKeyboard(
    page,
    page.getByLabel('Password', { exact: true }),
    page.getByRole('button', { name: 'Create account' }),
  );
});

test('a dialog with fields can be used while the keyboard is open', async ({ page }) => {
  await useScenario(page, customer);
  await page.goto('/account');
  await page.getByRole('button', { name: 'Delete account' }).click();
  const dialog = page.getByRole('dialog');
  await expectReachableWithKeyboard(
    page,
    dialog.getByLabel('Password', { exact: true }),
    dialog.getByRole('button', { name: 'Delete account' }),
  );
});
