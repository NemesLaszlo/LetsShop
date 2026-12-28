import { Component, inject, resource } from '@angular/core';
import { AppInfo } from '../../core/app-info';
import { StripeLoader } from '../../core/stripe-loader';
import { LoadState } from '../../shared/states/load-state';
import { StatePanel } from '../../shared/states/state-panel';

/** Not built yet, except that it loads the script of Stripe, which no other page does. */
@Component({
  selector: 'app-payment-page',
  imports: [LoadState, StatePanel],
  template: `
    <h1>Payment</h1>
    <app-load-state [of]="stripe" />
    @if (stripe.hasValue()) {
      <app-state-panel heading="Not built yet" text="The payment form follows." />
    }
  `,
})
export class PaymentPage {
  private readonly loader = inject(StripeLoader);
  private readonly info = inject(AppInfo);
  /** While payments are simulated, there is nothing to load. */
  protected readonly stripe = resource({
    loader: async () => (this.info.payments().mode === 'Demo' ? null : this.loader.load()),
  });
}
