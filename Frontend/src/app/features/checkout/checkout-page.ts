import { Component, computed, effect, inject, input, untracked } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { Router, RouterLink } from '@angular/router';
import { EmptyStateComponent } from '@components/common/empty-state/empty-state.component';
import { PageStatusComponent } from '@components/common/page-status/page-status.component';
import { links } from '@constants/links';
import { PageTitleService } from '@services/app/page-title.service';
import { ScreenService } from '@services/screen/screen.service';
import { OrderSummary } from '../../shared/order/order-summary';
import { AddressStep } from './address-step';
import { Checkout } from './checkout';
import { DeliveryStep } from './delivery-step';
import { ReviewStep } from './review-step';
import { CheckoutSteps, Step, stepNames, steps } from './steps';

/** The steps before the payment, with the total beside or below them. */
@Component({
  selector: 'app-checkout-page',
  imports: [
    AddressStep,
    CheckoutSteps,
    DeliveryStep,
    PageStatusComponent,
    MatButton,
    OrderSummary,
    ReviewStep,
    RouterLink,
    EmptyStateComponent,
  ],
  providers: [Checkout],
  templateUrl: './checkout-page.html',
  styleUrl: './checkout-page.scss',
})
export class CheckoutPage {
  protected readonly checkout = inject(Checkout);
  protected readonly screen = inject(ScreenService);
  protected readonly links = links;

  /** From the address */
  readonly step = input.required<string>();
  private readonly known = computed(() => steps.find((one) => one === this.step()));
  /** Undefined for a step that needs an answer from one before it. */
  protected readonly shown = computed<Step | undefined>(() => {
    const step = this.known();
    return step && steps.indexOf(step) <= steps.indexOf(this.checkout.open()) ? step : undefined;
  });
  protected readonly heading = computed(() =>
    this.checkout.data.hasValue() && this.checkout.obstacle()
      ? 'Checkout'
      : stepNames[this.known() ?? 'address'],
  );

  constructor() {
    const router = inject(Router);
    const pageTitle = inject(PageTitleService);
    effect(() => pageTitle.set(this.heading()));
    effect(() => {
      if (!this.checkout.data.hasValue() || this.checkout.obstacle() || this.shown()) return;
      const step = this.known() ? this.checkout.open() : 'address';
      untracked(() => void router.navigateByUrl(links.checkoutStep(step), { replaceUrl: true }));
    });
  }
}
