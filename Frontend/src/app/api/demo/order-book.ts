import { brands, Good, goods, moveStock, nameOf } from '@services/api/demo/data/goods';
import { Kept, refusal, scenario, stripePayment } from '@services/api/demo/data/scenario';
import { AdminOrder, OrderActor, OrderEventType } from '../admin/orders-api';
import { OrderItem, OrderStatus } from '../orders-api';
import { newId } from '../../core/new-id';
import { annasAddress } from './addresses';
import { me, people } from './people';

/** The orders of the demo, for the pages of the customers and for those of the administration. */

const minute = 60_000;
const day = 24 * 60 * minute;

export interface StoredOrder extends AdminOrder {
  /** The user name. */
  owner: string;
  /** The checkout that it came from. The same one never gives a second order. */
  checkoutId: string | null;
  /** How often somebody tried to pay without success. */
  failedTries: number;
}

export function toItem(
  { id, name, brandId, price, pictureIds }: Good,
  quantity: number,
): OrderItem {
  const brand = nameOf(brands, brandId);
  return {
    productId: id,
    name,
    brand,
    unitPrice: price,
    quantity,
    pictureId: pictureIds[0] ?? null,
  };
}

export function newEvent(type: OrderEventType, actor: OrderActor, note: string | null = null) {
  const administrator = actor === 'Administrator' ? (me()?.displayName ?? null) : null;
  return { id: newId(), type, note, actor, administrator, createdAt: new Date() };
}

/** An unpaid order as it is right after it was placed. */
export function newOrder(
  owner: string,
  items: OrderItem[],
  delivery: { name: string; deliveryTime: string; price: number },
): StoredOrder {
  const subtotal = items.reduce((sum, { unitPrice, quantity }) => sum + unitPrice * quantity, 0);
  return {
    id: newId(),
    owner,
    checkoutId: null,
    failedTries: 0,
    number: 100_000,
    createdAt: new Date(),
    status: 'PendingPayment',
    items,
    subtotal,
    deliveryPrice: delivery.price,
    total: subtotal + delivery.price,
    refundedAmount: 0,
    email: `${owner}@example.com`,
    address: annasAddress,
    deliveryMethod: delivery.name,
    deliveryTime: delivery.deliveryTime,
    trackingNumber: null,
    reservedUntil: new Date(Date.now() + 30 * minute),
    canPay: true,
    canCancel: true,
    paymentError: null,
    refunds: [],
    isDemo: scenario().payments !== 'Stripe',
    buyer: people.value.find(({ userName }) => userName === owner)?.displayName ?? owner,
    disputes: [],
    history: [newEvent('Created', 'Customer')],
    isLive: null,
    refundable: 0,
    openAttention: [],
    paymentUrl: null,
  };
}

/** Anna has one order in each state. The others fill a second page of the list in the administration. */
function firstOrders(): StoredOrder[] {
  const states: OrderStatus[] = [
    'PendingPayment',
    'Paid',
    'Shipped',
    'Delivered',
    'Canceled',
    'Refunded',
  ];
  const buyers = ['mei', 'oskar', 'noor', 'elif'];
  const standard = { name: 'Standard', deliveryTime: '3 to 5 days', price: 500 };
  return Array.from({ length: 27 }, (_, index) => {
    const isAnnas = index < states.length;
    const status = isAnnas ? states[index] : states[1 + (index % 3)];
    const chosen = [goods.value[(index * 5 + 1) % 18], goods.value[(index * 7 + 10) % 18]];
    const order = newOrder(
      isAnnas ? 'anna' : buyers[index % buyers.length],
      chosen.slice(0, 1 + (index % 2)).map((good, at) => toItem(good, 1 + at)),
      standard,
    );
    order.id = `o${index + 1}`;
    order.number = 100_027 - index;
    order.createdAt = new Date(Date.now() - (isAnnas ? index * 4 : index) * day - 5 * minute);
    order.history[0].createdAt = order.createdAt;
    order.status = status;
    if (status === 'Shipped' || status === 'Delivered') {
      order.trackingNumber = `TRK-2047-${8800 + index}`;
    }
    if (status === 'Refunded') order.refundedAmount = order.total;
    if (index === 1) {
      const createdAt = new Date(Date.now() - 2 * day);
      order.openAttention = [
        { id: 'n2', text: 'The refund of $20.00 failed. Pay it back in another way.', createdAt },
        { id: 'n1', text: 'The bank asks for papers about this payment.', createdAt },
      ];
    }
    return order;
  });
}

const book = new Kept<StoredOrder[]>('orders', firstOrders);

/** A bank debit can take days. Until then nobody can pay or cancel the order. */
export function isAtTheBank({ id, status }: StoredOrder): boolean {
  return status === 'PendingPayment' && stripePayment(id)?.status === 'processing';
}

/** What a job of the server does: an order that nobody paid in time gives its goods back. */
function endLateOrders(): void {
  const isLate = (order: StoredOrder) =>
    order.status === 'PendingPayment' &&
    !['processing', 'succeeded'].includes(stripePayment(order.id)?.status ?? '') &&
    (order.reservedUntil?.getTime() ?? Infinity) < Date.now();
  const late = book.value.filter(isLate);
  if (late.length === 0) return;
  late.forEach(({ items }) => moveStock(items));
  book.value = book.value.map((order) =>
    late.includes(order)
      ? {
          ...order,
          status: 'Canceled',
          history: [...order.history, newEvent('Canceled', 'Shop', 'The time to pay was over.')],
        }
      : order,
  );
}

/** Newest first, with what follows from the state. */
export function orders(): StoredOrder[] {
  if (scenario().empty) return [];
  endLateOrders();
  return book.value.map((order) => {
    const isUnpaid = order.status === 'PendingPayment' && !isAtTheBank(order);
    const hasMoney = ['Paid', 'Shipped', 'Delivered'].includes(order.status);
    return {
      ...order,
      canPay: isUnpaid && (order.reservedUntil?.getTime() ?? 0) > Date.now(),
      canCancel: isUnpaid,
      reservedUntil: isUnpaid ? order.reservedUntil : null,
      refundable: hasMoney ? order.total - order.refundedAmount : 0,
    };
  });
}

/** Without `owner`, the order of anybody. */
export function findOrder(id: string, owner?: string): StoredOrder {
  const order = orders().find((one) => one.id === id && (!owner || one.owner === owner));
  if (!order) throw refusal(404, 'OrderNotFound');
  return order;
}

export function addOrder(order: StoredOrder): StoredOrder {
  const number = Math.max(...book.value.map((one) => one.number)) + 1;
  book.value = [{ ...order, number }, ...book.value];
  return findOrder(order.id);
}

/** Refused when the order is in none of the states `from`, as somebody else was faster. */
export function changeOrder(
  id: string,
  from: readonly OrderStatus[],
  change: (order: StoredOrder) => Partial<StoredOrder>,
): StoredOrder {
  const order = findOrder(id);
  if (!from.includes(order.status)) throw refusal(409, 'OrderWrongStatus');
  book.value = book.value.map((one) => (one.id === id ? { ...one, ...change(order) } : one));
  return findOrder(id);
}

/** The goods come back into stock. */
export function cancelOrder(id: string, actor: OrderActor, note?: string): StoredOrder {
  return changeOrder(id, ['PendingPayment'], ({ items, history }) => {
    moveStock(items);
    return { status: 'Canceled', history: [...history, newEvent('Canceled', actor, note)] };
  });
}
