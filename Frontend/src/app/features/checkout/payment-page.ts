import { Component, effect, inject, input, signal, untracked } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { MatButton } from '@angular/material/button';
import { Router } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { PageStatusComponent } from '@components/common/page-status/page-status.component';
import { links } from '@constants/links';
import { ScreenService } from '@services/screen/screen.service';
import { ToastService } from '@services/toast/toast.service';
import { Order, OrdersApi } from '../../api/orders-api';
import { OrderAgain } from '../../shared/order/order-again';
import { OrderSummary } from '../../shared/order/order-summary';
import { PaymentForm } from '../../shared/payment-form/payment-form';
import { CheckoutSteps } from './steps';

/** The last step. An order that does not wait for its payment any more, for example because it is paid, has its own page. */
@Component({
  selector: 'app-payment-page',
  imports: [CheckoutSteps, PageStatusComponent, MatButton, OrderSummary, PaymentForm],
  template: `
    <app-checkout-steps current="payment" />
    <div class="page-head"><h1>Payment</h1></div>
    <app-page-status [of]="order" />
    @if (order.hasValue() && order.value().status === 'PendingPayment') {
      @let shown = order.value();
      @if (screen.isPhone()) {
        <app-order-summary
          class="panel folded"
          folded
          [items]="shown.items"
          [subtotal]="shown.subtotal"
          [delivery]="shown.deliveryPrice"
          [total]="shown.total"
        />
      }
      <div class="columns">
        <div class="stack">
          <app-payment-form [order]="shown" [(busy)]="isPaying" (changed)="order.set($event)" />
          @if (shown.canCancel) {
            <div class="back">
              <button
                matButton
                type="button"
                aria-describedby="what-back-does"
                [disabled]="isPaying() || isLeaving()"
                disabledInteractive
                (click)="back(shown)"
              >
                Back to the basket
              </button>
              <p id="what-back-does" class="muted small">
                This cancels the order and puts its products back into your basket.
              </p>
            </div>
          }
        </div>
        @if (!screen.isPhone()) {
          <section class="panel summary" aria-label="Summary">
            <app-order-summary
              [items]="shown.items"
              [subtotal]="shown.subtotal"
              [delivery]="shown.deliveryPrice"
              [total]="shown.total"
            />
          </section>
        }
      </div>
    }
  `,
  styles: `
    .columns > .stack {
      max-width: 35rem;
    }
    .back {
      padding-top: 0.5rem;
      border-top: 1px solid var(--mat-sys-outline-variant);

      button {
        margin-left: -0.75rem;
      }
    }
  `,
  styleUrl: './checkout-page.scss',
})
export class PaymentPage {
  private readonly api = inject(OrdersApi);
  private readonly again = inject(OrderAgain);
  private readonly toasts = inject(ToastService);
  private readonly router = inject(Router);
  protected readonly screen = inject(ScreenService);

  /** From the address */
  readonly orderId = input.required<string>();
  protected readonly isPaying = signal(false);
  protected readonly isLeaving = signal(false);
  protected readonly order = rxResource({
    params: () => this.orderId(),
    stream: ({ params }) => this.api.order(params),
  });

  constructor() {
    effect(() => {
      if (!this.order.hasValue() || untracked(this.isLeaving)) return;
      const { id, status } = this.order.value();
      if (status === 'PendingPayment') return;
      untracked(() => void this.router.navigateByUrl(links.order(id), { replaceUrl: true }));
    });
  }

  protected async back(order: Order): Promise<void> {
    if (this.isPaying() || this.isLeaving()) return;
    this.isLeaving.set(true);
    try {
      await firstValueFrom(this.api.cancel(order.id));
      await this.again.run(order);
    } catch (error) {
      this.toasts.failed(error);
      this.isLeaving.set(false);
      // It may be paid in the meantime, or canceled without its products being in the basket. Its page knows how to go on.
      this.order.reload();
    }
  }
}
