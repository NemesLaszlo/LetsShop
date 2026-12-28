import { Page } from '@playwright/test';

/**
 * Answers in place of js.stripe.com, so that no test needs the internet or an account. The script gives an object as small
 * as the pages need; whoever builds more of the payment form adds here what that form calls.
 */
export async function standInForStripe(page: Page): Promise<{ requests: string[] }> {
  const requests: string[] = [];
  await page.route('https://js.stripe.com/**', async (route) => {
    requests.push(route.request().url());
    await route.fulfill({
      contentType: 'text/javascript',
      body: 'window.Stripe = (key) => ({ key }); window.Stripe.version = "stand-in";',
    });
  });
  return { requests };
}
