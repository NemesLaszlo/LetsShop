import { Component, computed, inject, input, model, output, signal } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { MatProgressSpinner } from '@angular/material/progress-spinner';
import { firstValueFrom } from 'rxjs';
import { MoneyPipe } from '@pipes/money.pipe';
import { Order, OrdersApi } from '../../api/orders-api';
import { toAppError } from '../../core/http/app-error';
import { Notice } from '../notice';
import { PaymentAnswers } from './payment-answers';

type Outcome = 'Succeed' | 'Decline';

/** Two buttons in place of the payment form, while the shop only simulates payments. */
@Component({
  selector: 'app-demo-payment',
  imports: [MatButton, MatProgressSpinner, MoneyPipe, Notice],
  providers: [PaymentAnswers],
  template: `
    <app-notice>
      This shop only simulates payments. No money moves, whatever you press.
    </app-notice>
    @if (problem(); as text) {
      <app-notice tone="error" role="alert">{{ text }}</app-notice>
    }
    <div class="actions">
      <button
        matButton="filled"
        type="button"
        [disabled]="busy()"
        disabledInteractive
        [showProgress]="chosen() === 'Succeed'"
        [attr.aria-label]="chosen() === 'Succeed' ? 'Please wait' : null"
        (click)="pay('Succeed')"
      >
        Pay {{ order().total | money }} (demo)
        @if (chosen() === 'Succeed') {
          <mat-progress-spinner
            progressIndicator
            mode="indeterminate"
            diameter="20"
            aria-hidden="true"
          />
        }
      </button>
      <button
        matButton="outlined"
        type="button"
        [disabled]="busy()"
        disabledInteractive
        (click)="pay('Decline')"
      >
        Decline (demo)
      </button>
    </div>
  `,
  styles: `
    :host {
      display: grid;
      gap: 1rem;
    }
    @media (max-width: 719.98px) {
      .actions {
        display: grid;
      }
    }
  `,
})
export class DemoPayment {
  private readonly orders = inject(OrdersApi);
  private readonly answers = inject(PaymentAnswers);

  readonly order = input.required<Order>();
  readonly busy = model(false);
  readonly changed = output<Order>();

  protected readonly chosen = signal<Outcome | null>(null);
  private readonly failure = signal<string | null>(null);
  protected readonly problem = computed(() => this.failure() ?? this.order().paymentError);

  protected async pay(outcome: Outcome): Promise<void> {
    // A disabled button that keeps the focus still reports clicks.
    if (this.busy()) return;
    this.busy.set(true);
    this.chosen.set(outcome);
    this.failure.set(null);
    const { id } = this.order();
    try {
      this.answers.give(this.changed, await firstValueFrom(this.orders.payDemo(id, outcome)));
    } catch (error) {
      if (!(await this.answers.renew(this.changed, id, error))) {
        this.failure.set(toAppError(error).text);
      }
    } finally {
      this.answers.ifStillHere(() => {
        this.busy.set(false);
        this.chosen.set(null);
      });
    }
  }
}
