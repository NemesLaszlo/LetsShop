import { inject, Injectable } from '@angular/core';
import { map, Observable } from 'rxjs';
import { ApiService } from '@services/api/api.service';
import {
  deliveryMethodsListRequest,
  ordersCreateRequest,
} from '@services/api/generated/@angular/common.gen';
import { CheckoutApi, DeliveryMethod, NewOrder } from '../checkout-api';
import { Order } from '../orders-api';
import { toOrder } from './orders';

@Injectable()
export class ServerCheckoutApi extends CheckoutApi {
  private readonly server = inject(ApiService);

  deliveryMethods(): Observable<DeliveryMethod[]> {
    return this.server.send(deliveryMethodsListRequest());
  }

  placeOrder(order: NewOrder): Observable<Order> {
    return this.server.send(ordersCreateRequest({ body: order })).pipe(map(toOrder));
  }
}
