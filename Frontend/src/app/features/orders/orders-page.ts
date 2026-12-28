import { DatePipe } from '@angular/common';
import { Component, computed, inject, input } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { MatButton } from '@angular/material/button';
import { RouterLink } from '@angular/router';
import { EmptyStateComponent } from '@components/common/empty-state/empty-state.component';
import { PageStatusComponent } from '@components/common/page-status/page-status.component';
import { PaginatorComponent } from '@components/common/paginator/paginator.component';
import { links } from '@constants/links';
import { lastValue } from '@helpers/last-value';
import { numberIn } from '@helpers/number-in';
import { MoneyPipe } from '@pipes/money.pipe';
import { OrdersApi } from '../../api/orders-api';
import { cardTable } from '../../shared/card-table';
import { OrderStatusText } from '../../shared/order/order-status';

const pageSize = 10;

/** The orders of the signed-in customer, newest first. */
@Component({
  selector: 'app-orders-page',
  imports: [
    ...cardTable,
    DatePipe,
    PageStatusComponent,
    MatButton,
    MoneyPipe,
    OrderStatusText,
    PaginatorComponent,
    RouterLink,
    EmptyStateComponent,
  ],
  template: `
    <div class="page-head"><h1>Orders</h1></div>
    <app-page-status [of]="orders" [hasOld]="!!list()" />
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
        <app-empty-state icon="orders" heading="No orders yet">
          <a matButton="outlined" [routerLink]="links.shop">Go to the shop</a>
        </app-empty-state>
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
