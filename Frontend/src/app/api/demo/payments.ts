import { stripePayment } from '@services/api/demo/data/scenario';
import { newId } from '../../core/new-id';
import { cancelOrder, changeOrder, findOrder, newEvent, StoredOrder } from './order-book';

/** What the server does about the payment of an order, for simulated payments and for those at the stand-in for Stripe. */

/** After so many failed tries the shop gives up and cancels the order. */
export const maxTries = 10;

export function payOrder(id: string): StoredOrder {
  return changeOrder(id, ['PendingPayment'], ({ history }) => ({
    status: 'Paid',
    paymentError: null,
    history: [...history, newEvent('Paid', 'Shop')],
  }));
}

export function declineOrder(id: string, reason: string, tries: number): StoredOrder {
  const order = changeOrder(id, ['PendingPayment'], () => ({
    paymentError: reason,
    failedTries: tries,
  }));
  return tries >= maxTries ? cancelOrder(id, 'Shop') : order;
}

/** Money that arrives for a canceled order goes back, once. The order stays canceled. */
function payBack(order: StoredOrder): StoredOrder {
  if (order.refunds.length > 0) return order;
  const refund = {
    id: newId(),
    amount: order.total,
    status: 'Pending' as const,
    createdAt: new Date(),
    source: 'LatePayment' as const,
    reason: 'The payment arrived after the order was canceled.',
    administrator: null,
  };
  return changeOrder(order.id, ['Canceled'], () => ({
    refunds: [refund],
    refundedAmount: order.total,
  }));
}

/** Asks "Stripe" how the payment is, and does what follows from it. */
export function checkPayment(id: string): StoredOrder {
  const order = findOrder(id);
  const payment = stripePayment(id);
  if (order.isDemo || !payment) return order;
  if (order.status === 'Canceled' && payment.status === 'succeeded') return payBack(order);
  if (order.status !== 'PendingPayment') return order;
  if (payment.status === 'succeeded') return payOrder(id);
  if (payment.status === 'failed') {
    return declineOrder(id, payment.error ?? 'The payment failed.', payment.tries);
  }
  return order;
}
