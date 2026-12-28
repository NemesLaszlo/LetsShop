import { Component, computed, input } from '@angular/core';
import { OrderStatus } from '../../api/orders-api';

export const orderStatusTexts: Record<OrderStatus, string> = {
  PendingPayment: 'Waiting for payment',
  Paid: 'Paid',
  Shipped: 'Shipped',
  Delivered: 'Delivered',
  Canceled: 'Canceled',
  Refunded: 'Paid back',
};

/** The state of an order: its name, with a mark that is full while something is still to be done. */
@Component({
  selector: 'app-order-status',
  template: '{{ text() }}',
  styles: `
    :host {
      display: inline-flex;
      align-items: center;
      gap: 0.5rem;
    }
    :host::before {
      content: '';
      flex: none;
      width: 8px;
      height: 8px;
      border: 2px solid var(--mat-sys-outline);
      border-radius: 50%;
    }
    :host(.waits)::before {
      border-color: var(--app-brand);
      background: var(--app-brand);
    }
    :host(.works)::before {
      border-color: var(--mat-sys-on-surface-variant);
      background: var(--mat-sys-on-surface-variant);
    }
  `,
  host: {
    '[class.waits]': 'status() === "PendingPayment"',
    '[class.works]': 'status() === "Paid" || status() === "Shipped"',
  },
})
export class OrderStatusText {
  readonly status = input.required<OrderStatus>();
  protected readonly text = computed(() => orderStatusTexts[this.status()]);
}
