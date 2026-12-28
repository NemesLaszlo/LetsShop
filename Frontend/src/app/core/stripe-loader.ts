import { inject, Injectable } from '@angular/core';
import type { Stripe } from '@stripe/stripe-js';
import { AppInfo } from './app-info';
import { AppError } from './http/app-error';

/**
 * Loads the script of Stripe, and only when somebody asks for it: the payment form does, no other page. The script has to
 * come from js.stripe.com itself and is never a part of our files.
 */
@Injectable({ providedIn: 'root' })
export class StripeLoader {
  private readonly info = inject(AppInfo);

  /** May be called again after a failure. */
  async load(): Promise<Stripe> {
    const key = this.info.payments().publishableKey;
    if (!key) throw new AppError('unavailable', 'Payments are not set up yet.');
    try {
      // "pure", because the main entry of the package loads the script on every page as soon as it is imported.
      const { loadStripe } = await import('@stripe/stripe-js/pure');
      const stripe = await loadStripe(key, { locale: 'en' });
      if (stripe) return stripe;
    } catch (cause) {
      throw this.notLoaded(cause);
    }
    throw this.notLoaded();
  }

  private notLoaded(cause?: unknown): AppError {
    return new AppError(
      'unavailable',
      'The payment form could not be loaded. Check your connection, and whether something in your browser blocks js.stripe.com.',
      { cause },
    );
  }
}
