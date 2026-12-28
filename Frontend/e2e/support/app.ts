import { expect, Page, test } from '@playwright/test';
import type { Scenario } from '../../src/app/api/demo/scenario';

/** Starts the page with this behavior of the demo data. Without a user, nobody is signed in. */
export async function useScenario(page: Page, scenario: Scenario): Promise<void> {
  await page.addInitScript((value) => {
    // Only at the start, so that a reload in the test keeps what the application changed.
    sessionStorage['letsshop.demo'] ??= value;
  }, JSON.stringify(scenario));
}

/** Changes the behavior while the page is open, for example a connection that comes back. */
export async function changeScenario(page: Page, change: Scenario): Promise<void> {
  await page.evaluate((more) => {
    const now = JSON.parse(sessionStorage['letsshop.demo'] ?? '{}') as object;
    sessionStorage['letsshop.demo'] = JSON.stringify({ ...now, ...more });
  }, change);
}

export const visitor: Scenario = {};
export const customer: Scenario = { user: 'anna' };
/** Has every permission. There is one person for each kind of work in api/demo/people.ts. */
export const administrator: Scenario = { user: 'mark' };

export const isPhone = () => test.info().project.name === 'phone';
/** The sizes with the names of the pages in the bar and in the menu of the administration. */
export const isWide = () => ['tablet-turned', 'desktop'].includes(test.info().project.name);

export const basketLink = (page: Page) => page.getByRole('link', { name: /^Basket, / });

/** Opens the menu with the links that are not in the bar: a drawer on a phone, a menu elsewhere. */
export async function openMenu(page: Page): Promise<void> {
  const name = isPhone() ? 'Open the menu' : /^Menu of /;
  await page.getByRole('button', { name }).click();
}

/** Fails the test for every error in the console, for example something that the Content-Security-Policy blocks. */
export function collectErrors(page: Page): string[] {
  const errors: string[] = [];
  page.on('console', (message) => {
    if (message.type() === 'error') errors.push(message.text());
  });
  page.on('pageerror', (error) => errors.push(error.message));
  return errors;
}

/** Waits until the page shows its heading and its data. */
export async function ready(page: Page, heading: string): Promise<void> {
  await expect(page.getByRole('heading', { name: heading, exact: true }).first()).toBeAttached();
  await expect(page.locator('app-loading')).toHaveCount(0);
  await page.waitForFunction(() =>
    [...document.images].every((image) => image.complete || image.loading === 'lazy'),
  );
  // The end of short animations.
  await page.waitForTimeout(300);
}
