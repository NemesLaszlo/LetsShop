import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { goods, moveStock } from '@services/api/demo/data/goods';
import { answerData, refusal, scenario } from '@services/api/demo/data/scenario';
import { newId } from '../../core/new-id';
import { maxAddresses } from '../addresses-api';
import { CheckoutApi, DeliveryMethod, NewOrder } from '../checkout-api';
import { Order } from '../orders-api';
import { addresses, findAddress, saveAddress } from './addresses';
import { countries } from './app';
import { basketContent, setBasketLines } from './basket';
import { deliveryMethods } from './delivery-methods';
import { addOrder, cancelOrder, isAtTheBank, newOrder, orders, toItem } from './order-book';
import { checkPayment } from './payments';

@Injectable()
export class DemoCheckoutApi extends CheckoutApi {
  deliveryMethods(): Observable<DeliveryMethod[]> {
    return answerData(() =>
      scenario().empty ? [] : deliveryMethods.value.filter(({ isActive }) => isActive),
    );
  }

  placeOrder(request: NewOrder): Observable<Order> {
    return answerData(() => {
      const { payments, user = 'anna' } = scenario();
      if (payments === 'NotConfigured') throw refusal(409, 'PaymentsNotConfigured');
      const before = orders().find(
        ({ owner, checkoutId }) => owner === user && checkoutId === request.checkoutId,
      );
      if (!before) return this.create(request, user);
      if (before.status === 'PendingPayment' && before.total === request.expectedTotal) {
        return before;
      }
      throw refusal(409, 'CheckoutUsed');
    });
  }

  private create(request: NewOrder, user: string): Order {
    if (basketContent().items.length === 0) throw refusal(409, 'BasketEmpty');
    const address = request.address ?? findAddress(request.addressId);
    if (!address) throw refusal(404, 'AddressNotFound');
    if (!countries.includes(address.country)) throw refusal(409, 'CountryNotServed');
    const method = deliveryMethods.value.find(
      ({ id, isActive }) => id === request.deliveryMethodId && isActive,
    );
    if (!method) throw refusal(404, 'DeliveryMethodNotFound');

    const { items } = basketContent();
    const gone = items.filter(({ problem }) => problem === 'Unavailable');
    if (gone.length > 0) {
      const productIds = gone.map(({ productId }) => productId);
      throw refusal(409, 'ProductUnavailable', { productIds });
    }
    const bought = items.flatMap(({ productId, quantity }) => {
      const good = goods.value.find(({ id }) => id === productId);
      return good ? toItem(good, quantity) : [];
    });
    const { firstName, lastName, line1, line2, city, state, postalCode, country } = address;
    const order = {
      ...newOrder(user, bought, method),
      checkoutId: request.checkoutId,
      email: request.email,
      address: { firstName, lastName, line1, line2, city, state, postalCode, country },
    };
    if (order.total !== request.expectedTotal) {
      throw refusal(409, 'TotalChanged', { total: order.total });
    }
    // A customer has one unpaid order at a time. One that is paid by now or that a bank is working on stays.
    orders()
      .filter((one) => one.owner === user && one.status === 'PendingPayment')
      .map(({ id }) => checkPayment(id))
      .filter((one) => one.status === 'PendingPayment' && !isAtTheBank(one))
      .forEach(({ id }) => cancelOrder(id, 'Shop', 'The customer started another checkout.'));
    const [short] = moveStock(bought.map((item) => ({ ...item, quantity: -item.quantity })));
    if (short) {
      const available = goods.value.find(({ id }) => id === short)?.stock ?? 0;
      throw refusal(409, 'NotEnoughStock', { productId: short, available });
    }

    setBasketLines([]);
    // With ten addresses the order is placed all the same, and this one is not saved.
    if (request.address && request.saveAddress && addresses.value.length < maxAddresses) {
      saveAddress({ ...request.address, id: newId(), isDefault: false });
    }
    return addOrder(order);
  }
}
