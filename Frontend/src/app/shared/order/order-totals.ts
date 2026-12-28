import { Component, computed, input } from '@angular/core';
import { MoneyPipe } from '@pipes/money.pipe';

/** Goods, delivery and total, for the basket, the checkout and an order. The server adds; this only shows. */
@Component({
  selector: 'app-order-totals',
  imports: [MoneyPipe],
  template: `
    <dl>
      <div>
        <dt>Products</dt>
        <dd>{{ subtotal() | money }}</dd>
      </div>
      <div>
        <dt>Delivery</dt>
        <dd>
          @if (delivery() === null) {
            <span class="muted">{{ undecided() }}</span>
          } @else if (delivery() === 0) {
            Free
          } @else {
            {{ delivery() ?? 0 | money }}
          }
        </dd>
      </div>
      <div class="total">
        <dt>Total</dt>
        <dd>{{ sum() | money }}</dd>
      </div>
      @if (refunded() > 0) {
        <div>
          <dt>Paid back</dt>
          <dd>{{ refunded() | money }}</dd>
        </div>
      }
    </dl>
  `,
  styles: `
    :host {
      display: block;
    }
    dl {
      display: grid;
      gap: 0.5rem;
    }
    div {
      display: flex;
      justify-content: space-between;
      gap: 1rem;
    }
    dd {
      text-align: right;
      font-variant-numeric: tabular-nums;
    }
    .total {
      margin-top: 0.25rem;
      padding-top: 0.75rem;
      border-top: 1px solid var(--mat-sys-outline-variant);
      font-size: 1.125rem;
      font-weight: 600;
    }
  `,
})
export class OrderTotals {
  readonly subtotal = input.required<number>();
  /** Null while no delivery method is chosen. The total is then that of the products. */
  readonly delivery = input.required<number | null>();
  /** Stands there while no delivery method is chosen. */
  readonly undecided = input('Chosen at checkout');
  /** The total of an order as the server says it. Without it, products and delivery are added. */
  readonly total = input<number>();
  readonly refunded = input(0);
  protected readonly sum = computed(() => this.total() ?? this.subtotal() + (this.delivery() ?? 0));
}
