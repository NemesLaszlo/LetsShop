import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { newId } from '../../core/new-id';
import { maxAddresses } from '../addresses-api';
import { CheckoutApi, DeliveryMethod, NewOrder } from '../checkout-api';
import { Order } from '../orders-api';
import { addresses, findAddress, saveAddress } from './addresses';
import { basketContent, setBasketLines } from './basket';
import { deliveryMethods } from './delivery-methods';
import { goods, moveStock } from './goods';
import { addOrder, cancelOrder, newOrder, orders, toItem } from './order-book';
import { answerData, refusal, scenario } from './scenario';

@Injectable()
export class DemoCheckoutApi extends CheckoutApi {
  /** The order that each checkout became, so that the same request twice gives one order. */
  private readonly placed = new Map<string, Order>();

  deliveryMethods(): Observable<DeliveryMethod[]> {
    return answerData(() =>
      scenario().empty ? [] : deliveryMethods.value.filter(({ isActive }) => isActive),
    );
  }

  placeOrder(request: NewOrder): Observable<Order> {
    return answerData(() => {
      const before = this.placed.get(request.checkoutId);
      if (before) return before;
      const order = this.create(request);
      this.placed.set(request.checkoutId, order);
      return order;
    });
  }

  private create(request: NewOrder): Order {
    const { payments, user = 'anna' } = scenario();
    if (payments === 'NotConfigured') throw refusal(409, 'PaymentsNotConfigured');

    const { items } = basketContent();
    if (items.length === 0) throw refusal(409, 'BasketEmpty');
    if (items.some(({ problem }) => problem === 'Unavailable')) {
      throw refusal(409, 'ProductUnavailable');
    }
    const method = deliveryMethods.value.find(({ id }) => id === request.deliveryMethodId);
    if (!method) throw refusal(404, 'DeliveryMethodNotFound');
    const address = request.address ?? findAddress(request.addressId);
    if (!address) throw refusal(404, 'AddressNotFound');

    const bought = items.flatMap(({ productId, quantity }) => {
      const good = goods.value.find(({ id }) => id === productId);
      return good ? toItem(good, quantity) : [];
    });
    const order = { ...newOrder(user, bought, method), address, email: request.email };
    if (order.total !== request.expectedTotal) {
      throw refusal(409, 'TotalChanged', { total: order.total });
    }
    const short = moveStock(bought.map((item) => ({ ...item, quantity: -item.quantity })));
    if (short.length > 0) throw refusal(409, 'NotEnoughStock', { productIds: short });

    // A customer has one unpaid order at a time.
    orders()
      .filter((one) => one.owner === user && one.status === 'PendingPayment')
      .forEach(({ id }) => cancelOrder(id, 'Customer'));
    setBasketLines([]);
    // With ten addresses the order is placed all the same, and this one is not saved.
    if (request.address && request.saveAddress && addresses.value.length < maxAddresses) {
      saveAddress({ ...request.address, id: newId(), isDefault: false });
    }
    return addOrder({ ...order, isDemo: payments !== 'Stripe' });
  }
}
