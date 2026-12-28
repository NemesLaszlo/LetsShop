import { inject, Injectable } from '@angular/core';
import { map, Observable } from 'rxjs';
import { CheckoutApi, DeliveryMethod, NewOrder } from '../checkout-api';
import { deliveryMethodsListRequest, ordersCreateRequest } from '../generated/@angular/common.gen';
import { Order } from '../orders-api';
import { toOrder } from './orders';
import { Server } from './server';

@Injectable()
export class ServerCheckoutApi extends CheckoutApi {
  private readonly server = inject(Server);

  deliveryMethods(): Observable<DeliveryMethod[]> {
    return this.server.send(deliveryMethodsListRequest());
  }

  placeOrder(order: NewOrder): Observable<Order> {
    return this.server.send(ordersCreateRequest({ body: order })).pipe(map(toOrder));
  }
}
