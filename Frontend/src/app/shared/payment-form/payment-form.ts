import { DatePipe } from '@angular/common';
import { Component, computed, effect, inject, input, model, output, signal } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { firstValueFrom } from 'rxjs';
import { ToastService } from '@services/toast/toast.service';
import { Order, OrdersApi } from '../../api/orders-api';
import { AppInfo } from '../../core/app-info';
import { errorTexts } from '../../core/http/error-texts';
import { Notice } from '../notice';
import { DemoPayment } from './demo-payment';
import { LastTry, PaymentAnswers } from './payment-answers';
import { StripePayment } from './stripe-payment';

const reasons = {
  notSetUp: 'Payments are not set up yet, so this order cannot be paid at the moment.',
  otherMode: String(errorTexts.OrderOfOtherMode),
  late: 'The time to pay is over, so this order will be canceled.',
  atTheBank:
    'Your bank is still working on the payment. With some ways to pay, that takes a few days.',
};

/**
 * Pays an order that waits for its payment, or says why that is not possible now. It never says that an order is paid: it
 * gives every order that the server answers with to the page, and the page shows what that says.
 *
 *     <app-payment-form [order]="order" [(busy)]="isPaying" (changed)="orders.set($event)" />
 */
@Component({
  selector: 'app-payment-form',
  imports: [DatePipe, DemoPayment, MatButton, Notice, StripePayment],
  providers: [PaymentAnswers],
  template: `
    @switch (way()) {
      @case ('stripe') {
        <app-stripe-payment
          [order]="order()"
          [lastTry]="lastTry()"
          [(busy)]="busy"
          (changed)="changed.emit($event)"
        />
      }
      @case ('demo') {
        <app-demo-payment [order]="order()" [(busy)]="busy" (changed)="changed.emit($event)" />
      }
      @default {
        <app-notice>{{ reason() }}</app-notice>
        <button
          matButton="outlined"
          type="button"
          [disabled]="isLooking()"
          disabledInteractive
          (click)="lookAgain()"
        >
          Look again
        </button>
      }
    }
    @if (order().canPay && order().reservedUntil; as until) {
      <p class="muted small">
        The products are reserved for you until {{ until | date: 'shortTime' }}. An order that is
        not paid by then is canceled.
      </p>
    }
  `,
  styles: `
    :host {
      display: grid;
      grid-template-columns: minmax(0, 1fr);
      justify-items: start;
      gap: 1rem;
    }
    app-stripe-payment,
    app-demo-payment {
      width: 100%;
    }
  `,
})
export class PaymentForm {
  private readonly orders = inject(OrdersApi);
  private readonly info = inject(AppInfo);
  private readonly answers = inject(PaymentAnswers);
  private readonly toasts = inject(ToastService);

  readonly order = input.required<Order>();
  readonly lastTry = input<LastTry>('none');
  /** A payment is on its way, or nobody knows yet how it went. Nothing else should happen to the order meanwhile. */
  readonly busy = model(false);
  /** The order as the server has it now. */
  readonly changed = output<Order>();

  protected readonly isLooking = signal(false);
  protected readonly way = computed(() => {
    const { canPay, isDemo, reservedUntil } = this.order();
    const { mode } = this.info.payments();
    if (mode === 'NotConfigured') return 'notSetUp';
    if (isDemo !== (mode === 'Demo')) return 'otherMode';
    if (canPay) return isDemo ? 'demo' : 'stripe';
    return reservedUntil && reservedUntil.getTime() <= Date.now() ? 'late' : 'atTheBank';
  });
  protected readonly reason = computed(() => {
    const way = this.way();
    return way === 'stripe' || way === 'demo' ? '' : reasons[way];
  });

  constructor() {
    // Nobody should fill in a form for an order that is canceled in the meantime.
    effect((onCleanup) => {
      const { canPay, reservedUntil } = this.order();
      const left = (reservedUntil?.getTime() ?? 0) - Date.now();
      if (!canPay || left <= 0) return;
      const timer = setTimeout(() => !this.busy() && void this.lookAgain(), left + 1000);
      onCleanup(() => clearTimeout(timer));
    });
  }

  protected async lookAgain(): Promise<void> {
    if (this.isLooking()) return;
    this.isLooking.set(true);
    try {
      const order = await firstValueFrom(this.orders.refreshPayment(this.order().id));
      this.answers.give(this.changed, order);
    } catch (error) {
      this.toasts.failed(error);
    } finally {
      this.isLooking.set(false);
    }
  }
}
