import { Observable } from 'rxjs';
import { PostalAddress } from './addresses-api';
import { Order } from './orders-api';

export interface DeliveryMethod {
  id: string;
  name: string;
  deliveryTime: string;
  description: string;
  price: number;
}

export interface NewOrder {
  /** Made with `newId()`. The same one never gives a second order, so the request can be sent again. */
  checkoutId: string;
  email: string;
  /** A saved address, or a new one in `address`. */
  addressId: string | null;
  address: PostalAddress | null;
  saveAddress: boolean;
  deliveryMethodId: string;
  /** What the page showed. The server calculates the total itself and refuses when it is another one. */
  expectedTotal: number;
}

export abstract class CheckoutApi {
  abstract deliveryMethods(): Observable<DeliveryMethod[]>;
  abstract placeOrder(order: NewOrder): Observable<Order>;
}
