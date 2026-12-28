import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { goods } from '@services/api/demo/data/goods';
import { answerData, pageOf, refusal, scenario, secretOf } from '@services/api/demo/data/scenario';
import { Page } from '@services/api/page';
import { Order, OrderQuery, OrdersApi } from '../orders-api';
import { basketLines, setBasketLines, withMore } from './basket';
import { cancelOrder, findOrder, isAtTheBank, orders } from './order-book';
import { checkPayment, declineOrder, payOrder } from './payments';

/** Anna when nobody is signed in, because the pages of orders need a login anyway. */
const owner = () => scenario().user ?? 'anna';
const own = (id: string) => findOrder(id, owner());

/** Stripe takes no smaller payment than 50 cents. */
const smallestPayment = 50;

@Injectable()
export class DemoOrdersApi extends OrdersApi {
  list({ page, pageSize }: OrderQuery): Observable<Page<Order>> {
    return answerData(() =>
      pageOf<Order>(
        orders().filter((order) => order.owner === owner()),
        page,
        pageSize,
      ),
    );
  }

  order(id: string): Observable<Order> {
    return answerData(() => own(id));
  }

  cancel(id: string): Observable<Order> {
    return answerData(() => {
      // "Stripe" is asked first, so that nobody loses an order that is paid already.
      const order = checkPayment(own(id).id);
      if (isAtTheBank(order)) throw refusal(409, 'PaymentInProgress');
      return cancelOrder(order.id, 'Customer');
    });
  }

  toBasket(id: string): Observable<void> {
    return answerData(() => {
      const { items } = own(id);
      const stock = new Map(goods.value.map((one) => [one.id, one.isActive ? one.stock : 0]));
      const wanted = items
        .map(({ productId, quantity }) => ({ productId, quantity }))
        .reduce(withMore, basketLines());
      const isAgain = (productId: string) => items.some((item) => item.productId === productId);
      setBasketLines(
        wanted
          .map((line) =>
            isAgain(line.productId)
              ? { ...line, quantity: Math.min(line.quantity, stock.get(line.productId) ?? 0) }
              : line,
          )
          .filter(({ quantity }) => quantity > 0),
      );
    });
  }

  startPayment(id: string): Observable<{ clientSecret: string }> {
    return answerData(() => {
      if (scenario().payments !== 'Stripe') throw refusal(409, 'PaymentsNotConfigured');
      const order = checkPayment(own(id).id);
      if (order.isDemo) throw refusal(409, 'OrderOfOtherMode');
      if (isAtTheBank(order)) throw refusal(409, 'PaymentInProgress');
      if (!order.canPay) throw refusal(409, 'OrderWrongStatus');
      if (order.total < smallestPayment) {
        cancelOrder(order.id, 'Shop');
        throw refusal(409, 'AmountTooSmall');
      }
      return { clientSecret: secretOf(order.id) };
    });
  }

  refreshPayment(id: string): Observable<Order> {
    return answerData(() => checkPayment(own(id).id));
  }

  payDemo(id: string, outcome: 'Succeed' | 'Decline'): Observable<Order> {
    return answerData(() => {
      if ((scenario().payments ?? 'Demo') !== 'Demo') throw refusal(404, 'NotFound');
      const order = own(id);
      return outcome === 'Succeed'
        ? payOrder(order.id)
        : declineOrder(order.id, 'Your card was declined.', order.failedTries + 1);
    });
  }
}
