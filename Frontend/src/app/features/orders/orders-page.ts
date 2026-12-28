import { DatePipe } from '@angular/common';
import { Component, computed, inject, input } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { MatButton } from '@angular/material/button';
import { RouterLink } from '@angular/router';
import { OrdersApi } from '../../api/orders-api';
import { links } from '../../core/links';
import { numberIn } from '../../core/number-in';
import { cardTable } from '../../shared/card-table';
import { lastValue } from '../../shared/last-value';
import { MoneyPipe } from '../../shared/money-pipe';
import { OrderStatusText } from '../../shared/order/order-status';
import { Paginator } from '../../shared/paginator';
import { LoadState } from '../../shared/states/load-state';
import { StatePanel } from '../../shared/states/state-panel';

const pageSize = 10;

/** The orders of the signed-in customer, newest first. */
@Component({
  selector: 'app-orders-page',
  imports: [
    ...cardTable,
    DatePipe,
    LoadState,
    MatButton,
    MoneyPipe,
    OrderStatusText,
    Paginator,
    RouterLink,
    StatePanel,
  ],
  template: `
    <div class="page-head"><h1>Orders</h1></div>
    <app-load-state [of]="orders" [hasOld]="!!list()" />
    @if (list(); as shown) {
      @if (shown.items.length > 0) {
        <table appCards label="Your orders">
          <thead>
            <tr appRow>
              <th appColumn>Order</th>
              <th appColumn>Date</th>
              <th appColumn>State</th>
              <th appColumn end>Total</th>
            </tr>
          </thead>
          <tbody>
            @for (order of shown.items; track order.id) {
              <tr appRow>
                <td appCell main>
                  <a class="row-link" [routerLink]="links.order(order.id)">{{ order.number }}</a>
                </td>
                <td appCell="Date">{{ order.createdAt | date: 'MMM d, y' }}</td>
                <td appCell="State"><app-order-status [status]="order.status" /></td>
                <td appCell="Total" end>{{ order.total | money }}</td>
              </tr>
            }
          </tbody>
        </table>
      } @else if (shown.total === 0) {
        <app-state-panel icon="orders" heading="No orders yet">
          <a matButton="outlined" [routerLink]="links.shop">Go to the shop</a>
        </app-state-panel>
      }
      <app-paginator [page]="pageNumber()" [pageSize]="pageSize" [total]="shown.total" />
    }
  `,
})
export class OrdersPage {
  private readonly api = inject(OrdersApi);
  /** From the address */
  readonly page = input<string>();

  protected readonly links = links;
  protected readonly pageSize = pageSize;
  protected readonly pageNumber = computed(() =>
    numberIn(this.page(), 1, Number.MAX_SAFE_INTEGER, 1),
  );
  protected readonly orders = rxResource({
    params: () => this.pageNumber(),
    stream: ({ params }) => this.api.list({ page: params, pageSize }),
  });
  protected readonly list = lastValue(this.orders);
}
