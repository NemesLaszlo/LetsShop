import { Observable } from 'rxjs';
import { Page } from '@services/api/page';
import { Order, OrderRefund, OrderStatus, RefundStatus } from '../orders-api';

export type OrderActor = 'Customer' | 'Administrator' | 'Shop' | 'Stripe';

export type OrderEventType =
  | 'Created'
  | 'Paid'
  | 'Canceled'
  | 'Shipped'
  | 'TrackingCorrected'
  | 'Delivered'
  | 'Refunded'
  | 'RefundedUndone'
  | 'DisputeChanged'
  | 'AttentionSet'
  | 'AttentionCleared'
  | 'Note';

export interface OrderEvent {
  id: string;
  type: OrderEventType;
  note: string | null;
  actor: OrderActor;
  /** Null for the other actors, and when the account is gone: "a former administrator". */
  administrator: string | null;
  createdAt: Date;
}

export interface AdminRefund extends OrderRefund {
  source: 'Admin' | 'LatePayment' | 'Dashboard';
  reason: string;
  administrator: string | null;
}

export interface Dispute {
  id: string;
  orderId: string;
  orderNumber: number;
  /** As Stripe calls it, such as "needs_response". */
  status: string;
  reason: string;
  amount: number;
  /** The last day for an answer. */
  dueBy: Date | null;
  createdAt: Date;
}

/** Something about an order that a person has to look at. Several can be open at once. */
export interface Attention {
  id: string;
  text: string;
  createdAt: Date;
}

export interface AdminOrder extends Order {
  buyer: string;
  refunds: AdminRefund[];
  disputes: Dispute[];
  history: OrderEvent[];
  /** Null for a simulated payment, and before there is one. */
  isLive: boolean | null;
  /** How much can still be paid back. */
  refundable: number;
  /** Newest first. */
  openAttention: Attention[];
  /** The payment in the Dashboard of Stripe. */
  paymentUrl: string | null;
}

export interface AdminOrderQuery {
  status?: OrderStatus;
  /** Only those that need attention. */
  attention?: boolean;
  /** A number or an email address. */
  search?: string;
  page: number;
  pageSize: number;
}

export interface NewRefund {
  /** Made with `newId()`. The same one never pays back twice. */
  refundId: string;
  amount: number;
  reason: string;
}

export interface RefundLine extends AdminRefund {
  orderId: string;
  orderNumber: number;
}

export interface MoneyQuery<TStatus> {
  status?: TStatus;
  page: number;
  pageSize: number;
}

/** Orders, refunds and disputes for the administration. What changes an order answers with the order as it is then. */
export abstract class AdminOrdersApi {
  abstract search(query: AdminOrderQuery): Observable<Page<AdminOrder>>;
  abstract order(id: string): Observable<AdminOrder>;
  abstract ship(id: string, trackingNumber: string | null): Observable<AdminOrder>;
  abstract correctTracking(id: string, trackingNumber: string | null): Observable<AdminOrder>;
  abstract deliver(id: string): Observable<AdminOrder>;
  abstract cancel(id: string): Observable<AdminOrder>;
  /** `clearAttentionUpTo`: the newest attention that the page showed. One that came meanwhile stays open. */
  abstract addNote(
    id: string,
    text: string,
    clearAttentionUpTo: string | null,
  ): Observable<AdminOrder>;
  /** Lets the server read payment, refunds and disputes from Stripe. */
  abstract sync(id: string): Observable<AdminOrder>;
  abstract refund(id: string, refund: NewRefund): Observable<AdminOrder>;
  abstract refunds(query: MoneyQuery<RefundStatus>): Observable<Page<RefundLine>>;
  abstract disputes(query: MoneyQuery<string>): Observable<Page<Dispute>>;
}
