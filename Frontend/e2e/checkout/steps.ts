import { expect, Page } from '@playwright/test';

/** From the first step to the review, with the saved address of Anna. */
export async function goToReview(page: Page, delivery = 'Standard'): Promise<void> {
  await page.getByRole('button', { name: 'Continue to delivery' }).click();
  await page.getByRole('radio', { name: new RegExp(`^${delivery}`) }).check();
  await page.getByRole('button', { name: 'Continue to review' }).click();
  await expect(page.getByRole('heading', { level: 1, name: 'Review' })).toBeVisible();
}

export async function placeOrder(page: Page): Promise<void> {
  await page.goto('/checkout');
  await goToReview(page);
  await page.getByRole('button', { name: 'Place order and pay' }).click();
  await expect(page).toHaveURL(/\/checkout\/payment\/.+/);
}

/** The states of the orders in the list of the customer, newest first. */
export async function orderStates(page: Page): Promise<string[]> {
  await page.goto('/orders');
  await expect(page.locator('app-order-status').first()).toBeVisible();
  return page.locator('app-order-status').allTextContents();
}
