import { Page } from '@playwright/test';

/** What to type as the number of the card, for each way in which a payment can go. The numbers are the test cards of Stripe. */
export const cards = {
  works: '4242424242424242',
  declined: '4000000000000002',
  /** Asks for approval on the page. */
  approval: '4000002500003155',
  /** Leaves the shop for the page of a bank, and comes back paid. */
  bank: 'bank',
  /** The same, but the bank said no. */
  bankDeclined: 'bank-declined',
  /** The bank needs days. */
  slow: 'slow',
  /** The money arrives at Stripe, but its answer is lost on the way back. */
  lost: 'lost',
};

/**
 * Answers in place of js.stripe.com, so that no test needs the internet or an account. Its payment form is one field for the
 * card. The payments are kept where the demo data looks for them (`StripePayment` in services/api/demo/data/scenario.ts), as the server
 * would ask Stripe.
 */
export async function standInForStripe(page: Page): Promise<{ requests: string[] }> {
  const requests: string[] = [];
  await page.route('https://js.stripe.com/**', async (route) => {
    requests.push(route.request().url());
    await route.fulfill({
      contentType: 'text/javascript',
      body: `window.Stripe = ${stripe.toString()}; window.Stripe.version = 'stand-in';`,
    });
  });
  return { requests };
}

/** How often each payment was sent to "Stripe", by its client secret. */
export async function triesAtStripe(page: Page): Promise<Record<string, number>> {
  const payments = await page.evaluate(() => sessionStorage['letsshop.demo.stripe'] as string);
  return Object.fromEntries(
    Object.entries(JSON.parse(payments ?? '{}') as Record<string, { tries: number }>).map(
      ([secret, { tries }]) => [secret, tries],
    ),
  );
}

/** The script itself. It runs in the page, so it can use nothing from this file. */
function stripe() {
  type Status = 'processing' | 'succeeded' | 'failed';
  const key = 'letsshop.demo.stripe';
  const read = () => JSON.parse(sessionStorage.getItem(key) ?? '{}') as Record<string, object>;

  return {
    elements: ({ clientSecret }: { clientSecret: string }) => {
      const field = document.createElement('input');
      field.setAttribute('aria-label', 'Card number');
      field.style.cssText =
        'width: 100%; height: 44px; padding: 0 12px; border: 1px solid #85817d; border-radius: 8px; font: inherit; color: inherit; background: none';
      const create = () => ({
        on: (event: string, run: () => void) => event === 'ready' && setTimeout(run, 50),
        mount: (place: HTMLElement) => place.append(field),
        destroy: () => field.remove(),
      });
      return { clientSecret, field, create, update: () => undefined };
    },

    confirmPayment: async ({
      elements: { clientSecret, field },
      confirmParams,
    }: {
      elements: { clientSecret: string; field: HTMLInputElement };
      confirmParams: { return_url: string };
    }) => {
      const card = field.value.replaceAll(' ', '');
      if (!card) return { error: { type: 'validation_error', message: 'Enter a card.' } };
      const before = read()[clientSecret] as { status: Status; tries: number } | undefined;
      const keep = (status: Status, error?: string) =>
        sessionStorage.setItem(
          key,
          JSON.stringify({
            ...read(),
            [clientSecret]: { status, error, tries: (before?.tries ?? 0) + 1 },
          }),
        );
      // Stripe takes the money for a payment only once.
      if (before?.status === 'succeeded') {
        return {
          error: { type: 'invalid_request_error', code: 'payment_intent_unexpected_state' },
        };
      }
      await new Promise((done) => setTimeout(done, 300));

      const comeBack = async (status: Status, error?: string) => {
        keep(status, error);
        const url = new URL(confirmParams.return_url);
        url.searchParams.set('payment_intent', 'pi_demo');
        url.searchParams.set('payment_intent_client_secret', clientSecret);
        // It says so also when it is not true. Only the server knows.
        url.searchParams.set('redirect_status', 'succeeded');
        location.assign(url);
        return new Promise(() => undefined);
      };
      const declined = 'Your card was declined.';
      switch (card) {
        case '4000000000000002':
          keep('failed', declined);
          return { error: { type: 'card_error', code: 'card_declined', message: declined } };
        case '4000002500003155': {
          const button = document.createElement('button');
          button.textContent = 'Approve the payment';
          button.style.cssText = 'position: fixed; inset: 30% 10% auto; z-index: 9; height: 60px';
          document.body.append(button);
          await new Promise((done) => button.addEventListener('click', done));
          button.remove();
          break;
        }
        case 'bank':
          return comeBack('succeeded');
        case 'bank-declined':
          return comeBack('failed', 'Your bank declined the payment.');
        case 'slow':
          keep('processing');
          return { paymentIntent: { status: 'processing' } };
        case 'lost':
          keep('succeeded');
          return { error: { type: 'api_connection_error', message: 'Network.' } };
      }
      keep('succeeded');
      return { paymentIntent: { status: 'succeeded' } };
    },
  };
}
