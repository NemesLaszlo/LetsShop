import { Observable } from 'rxjs';
import { Page } from '@services/api/page';
import { PostalAddress } from './addresses-api';

export type OrderStatus =
  'PendingPayment' | 'Paid' | 'Shipped' | 'Delivered' | 'Canceled' | 'Refunded';

export interface OrderItem {
  productId: string;
  // Name, brand and price as they were when the order was placed
  name: string;
  brand: string;
  unitPrice: number;
  quantity: number;
  /** The picture that the product has now. */
  pictureId: string | null;
}

export type RefundStatus = 'Pending' | 'Succeeded' | 'Failed';

export interface OrderRefund {
  id: string;
  amount: number;
  status: RefundStatus;
  createdAt: Date;
}

export interface Order {
  id: string;
  number: number;
  createdAt: Date;
  status: OrderStatus;
  items: OrderItem[];
  subtotal: number;
  deliveryPrice: number;
  total: number;
  refundedAmount: number;
  email: string;
  address: PostalAddress;
  deliveryMethod: string;
  deliveryTime: string;
  trackingNumber: string | null;
  /** Until then, an unpaid order holds its goods. */
  reservedUntil: Date | null;
  canPay: boolean;
  canCancel: boolean;
  /** Why the last try to pay failed. */
  paymentError: string | null;
  refunds: OrderRefund[];
  /** The payment is simulated. No money moves. */
  isDemo: boolean;
}

export interface OrderQuery {
  page: number;
  pageSize: number;
}

/** The orders of the signed-in customer. */
export abstract class OrdersApi {
  /** Newest first. */
  abstract list(query: OrderQuery): Observable<Page<Order>>;
  abstract order(id: string): Observable<Order>;
  abstract cancel(id: string): Observable<Order>;
  /** Puts the items into the basket again, as far as they are in stock. Call `Basket.refresh` afterwards. */
  abstract toBasket(id: string): Observable<void>;
  /** The client secret with which the payment form asks Stripe. */
  abstract startPayment(id: string): Observable<{ clientSecret: string }>;
  /** Lets the server ask Stripe. Whatever the form says, only this answer tells whether the order is paid. */
  abstract refreshPayment(id: string): Observable<Order>;
  /** Only while payments are simulated. */
  abstract payDemo(id: string, outcome: 'Succeed' | 'Decline'): Observable<Order>;
}
