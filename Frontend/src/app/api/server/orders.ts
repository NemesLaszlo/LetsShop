import { HttpRequest } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { map, Observable } from 'rxjs';
import { ApiService } from '@services/api/api.service';
import { dateOrNull, part, toPage } from '@services/api/convert';
import { OrderDto } from '@services/api/generated';
import {
  ordersCancelRequest,
  ordersGetRequest,
  ordersListRequest,
  ordersToBasketRequest,
  paymentsPayDemoRequest,
  paymentsRefreshRequest,
  paymentsStartRequest,
} from '@services/api/generated/@angular/common.gen';
import { Page } from '@services/api/page';
import { Order, OrderQuery, OrdersApi } from '../orders-api';
import { toPostalAddress } from './addresses';

export function toOrder(dto: OrderDto): Order {
  return {
    ...dto,
    createdAt: new Date(dto.createdAt),
    items: dto.items.map((item) => ({ ...item, pictureId: item.pictureId ?? null })),
    address: toPostalAddress(dto.address),
    trackingNumber: dto.trackingNumber ?? null,
    reservedUntil: dateOrNull(dto.reservedUntil),
    paymentError: dto.paymentError ?? null,
    refunds: dto.refunds.map((refund) => ({ ...refund, createdAt: new Date(refund.createdAt) })),
  };
}

@Injectable()
export class ServerOrdersApi extends OrdersApi {
  private readonly server = inject(ApiService);

  list(query: OrderQuery): Observable<Page<Order>> {
    return this.server
      .send(ordersListRequest({ query: part(query) }))
      .pipe(map((answer) => toPage(answer, query, toOrder)));
  }

  order(id: string): Observable<Order> {
    return this.answer(ordersGetRequest({ path: { id } }));
  }

  cancel(id: string): Observable<Order> {
    return this.answer(ordersCancelRequest({ path: { id } }));
  }

  toBasket(id: string): Observable<void> {
    return this.server.done(ordersToBasketRequest({ path: { id } }));
  }

  startPayment(id: string): Observable<{ clientSecret: string }> {
    return this.server.send(paymentsStartRequest({ path: { id } }));
  }

  refreshPayment(id: string): Observable<Order> {
    return this.answer(paymentsRefreshRequest({ path: { id } }));
  }

  payDemo(id: string, outcome: 'Succeed' | 'Decline'): Observable<Order> {
    return this.answer(paymentsPayDemoRequest({ path: { id }, body: { outcome } }));
  }

  private answer(request: HttpRequest<OrderDto>): Observable<Order> {
    return this.server.send(request).pipe(map(toOrder));
  }
}
