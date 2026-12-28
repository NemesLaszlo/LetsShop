import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { Order, OrderQuery, OrdersApi } from '../orders-api';
import { Page } from '../page';
import { basketLines, setBasketLines, withMore } from './basket';
import { cancelOrder, changeOrder, findOrder, newEvent, orders } from './order-book';
import { answerData, pageOf, refusal, scenario } from './scenario';

/** Anna when nobody is signed in, because the pages of orders need a login anyway. */
const owner = () => scenario().user ?? 'anna';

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
    return answerData(() => findOrder(id, owner()));
  }

  cancel(id: string): Observable<Order> {
    return answerData(() => cancelOrder(findOrder(id, owner()).id, 'Customer'));
  }

  toBasket(id: string): Observable<void> {
    return answerData(() => {
      const { items } = findOrder(id, owner());
      setBasketLines(
        items
          .map(({ productId, quantity }) => ({ productId, quantity }))
          .reduce(withMore, basketLines()),
      );
    });
  }

  startPayment(id: string): Observable<{ clientSecret: string }> {
    return answerData(() => {
      if (scenario().payments !== 'Stripe') throw refusal(409, 'PaymentsNotConfigured');
      return { clientSecret: `demo_${findOrder(id, owner()).id}` };
    });
  }

  /** The stand-in for the form of Stripe in the browser tests always pays. */
  refreshPayment(id: string): Observable<Order> {
    return this.payDemo(id, 'Succeed');
  }

  payDemo(id: string, outcome: 'Succeed' | 'Decline'): Observable<Order> {
    return answerData(() =>
      changeOrder(findOrder(id, owner()).id, ['PendingPayment'], ({ history }) =>
        outcome === 'Succeed'
          ? { status: 'Paid', paymentError: null, history: [...history, newEvent('Paid', 'Shop')] }
          : { paymentError: 'Your card was declined.' },
      ),
    );
  }
}
