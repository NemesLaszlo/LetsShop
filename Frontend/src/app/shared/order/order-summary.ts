import { booleanAttribute, Component, computed, input, signal } from '@angular/core';
import { MatIcon } from '@angular/material/icon';
import { RouterLink } from '@angular/router';
import { ProductPictureComponent } from '@components/common/product-picture/product-picture.component';
import { links } from '@constants/links';
import { MoneyPipe } from '@pipes/money.pipe';
import { OrderTotals } from './order-totals';

/** What both an item of the basket and one of an order have. */
export interface SummaryItem {
  productId: string;
  name: string;
  quantity: number;
  unitPrice: number;
  pictureId: string | null;
}

/** What is ordered and what it costs. `folded` is for a phone, where only the total stands there until somebody opens it. */
@Component({
  selector: 'app-order-summary',
  imports: [MatIcon, MoneyPipe, OrderTotals, ProductPictureComponent, RouterLink],
  template: `
    @if (folded()) {
      <button
        type="button"
        [attr.aria-expanded]="isOpen()"
        aria-controls="order-summary"
        (click)="isOpen.set(!isOpen())"
      >
        <span>{{ delivery() === null ? 'Total without delivery' : 'Total' }}</span>
        <strong>{{ sum() | money }}</strong>
        <mat-icon svgIcon="open" [class.up]="isOpen()" />
      </button>
    }
    <div id="order-summary" [hidden]="folded() && !isOpen()">
      <ul role="list" aria-label="Products">
        @for (item of items(); track item.productId) {
          <li>
            <app-product-picture sizes="48px" [pictureId]="item.pictureId" />
            @if (linked()) {
              <a [routerLink]="links.product(item.productId)">{{ item.name }}</a>
            } @else {
              <span class="name">{{ item.name }}</span>
            }
            <span class="price">{{ item.quantity }} × {{ item.unitPrice | money }}</span>
          </li>
        }
      </ul>
      <app-order-totals
        [subtotal]="subtotal()"
        [delivery]="delivery()"
        undecided="Not chosen yet"
        [total]="sum()"
        [refunded]="refunded()"
      />
    </div>
  `,
  styles: `
    :host {
      display: block;
    }
    button {
      display: grid;
      grid-template-columns: minmax(0, 1fr) auto auto;
      align-items: center;
      gap: 0.5rem;
      width: 100%;
      min-height: 48px;
      padding: 0 0.75rem 0 1rem;
      border: 0;
      border-radius: inherit;
      background: none;
      color: inherit;
      font: inherit;
      text-align: left;
      cursor: pointer;
    }
    strong,
    .price {
      font-variant-numeric: tabular-nums;
    }
    mat-icon {
      transition: transform 0.15s;
    }
    .up {
      transform: rotate(180deg);
    }
    button + div {
      padding: 0.25rem 1rem 1rem;
    }
    ul {
      display: grid;
      gap: 0.75rem;
      margin-bottom: 1.25rem;
    }
    li {
      display: grid;
      grid-template-columns: 48px minmax(0, 1fr) auto;
      align-items: center;
      gap: 0.75rem;
    }
    app-product-picture {
      --app-tile-corner: 6px;
    }
    a,
    .name {
      overflow-wrap: anywhere;
    }
    // As high as the picture beside it, so that a finger hits it.
    a {
      display: flex;
      align-items: center;
      min-height: 48px;
      color: inherit;
      text-decoration: none;

      &:hover {
        text-decoration: underline;
      }
    }
  `,
})
export class OrderSummary {
  readonly items = input.required<readonly SummaryItem[]>();
  readonly subtotal = input.required<number>();
  /** Null while no delivery method is chosen. */
  readonly delivery = input.required<number | null>();
  /** The total of an order as the server says it. Without it, products and delivery are added. */
  readonly total = input<number>();
  readonly refunded = input(0);
  readonly folded = input(false, { transform: booleanAttribute });
  /** The names lead to the products. Not in the checkout, where that would only lead away. */
  readonly linked = input(false, { transform: booleanAttribute });

  protected readonly links = links;
  protected readonly isOpen = signal(false);
  protected readonly sum = computed(() => this.total() ?? this.subtotal() + (this.delivery() ?? 0));
}
