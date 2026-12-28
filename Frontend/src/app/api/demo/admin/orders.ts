import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { answerData, pageOf, refusal } from '@services/api/demo/data/scenario';
import { Page } from '@services/api/page';
import {
  AdminOrder,
  AdminOrderQuery,
  AdminOrdersApi,
  Dispute,
  MoneyQuery,
  NewRefund,
  RefundLine,
} from '../../admin/orders-api';
import { RefundStatus } from '../../orders-api';
import { cancelOrder, changeOrder, findOrder, newEvent, orders } from '../order-book';

@Injectable()
export class DemoAdminOrdersApi extends AdminOrdersApi {
  search({ status, attention, search, page, pageSize }: AdminOrderQuery) {
    return answerData(() => {
      const text = search?.trim().toLowerCase() ?? '';
      const found = orders().filter(
        (order) =>
          (!status || order.status === status) &&
          (!attention || order.openAttention.length > 0) &&
          `${order.number} ${order.email}`.includes(text),
      );
      return pageOf<AdminOrder>(found, page, pageSize);
    });
  }

  order(id: string): Observable<AdminOrder> {
    return answerData(() => findOrder(id));
  }

  ship(id: string, trackingNumber: string | null): Observable<AdminOrder> {
    return answerData(() =>
      changeOrder(id, ['Paid'], ({ history }) => ({
        status: 'Shipped',
        trackingNumber,
        history: [...history, newEvent('Shipped', 'Administrator')],
      })),
    );
  }

  correctTracking(id: string, trackingNumber: string | null): Observable<AdminOrder> {
    return answerData(() =>
      changeOrder(id, ['Shipped'], ({ history }) => ({
        trackingNumber,
        history: [...history, newEvent('TrackingCorrected', 'Administrator')],
      })),
    );
  }

  deliver(id: string): Observable<AdminOrder> {
    return answerData(() =>
      changeOrder(id, ['Shipped'], ({ history }) => ({
        status: 'Delivered',
        history: [...history, newEvent('Delivered', 'Administrator')],
      })),
    );
  }

  cancel(id: string): Observable<AdminOrder> {
    return answerData(() => cancelOrder(id, 'Administrator'));
  }

  addNote(id: string, text: string, clearAttentionUpTo: string | null): Observable<AdminOrder> {
    return answerData(() =>
      changeOrder(id, [findOrder(id).status], ({ history, openAttention }) => {
        const newest = openAttention.findIndex((one) => one.id === clearAttentionUpTo);
        const type = newest < 0 ? 'Note' : 'AttentionCleared';
        return {
          openAttention: newest < 0 ? openAttention : openAttention.slice(0, newest),
          history: [...history, newEvent(type, 'Administrator', text)],
        };
      }),
    );
  }

  sync(id: string): Observable<AdminOrder> {
    return this.order(id);
  }

  refund(id: string, { refundId, amount, reason }: NewRefund): Observable<AdminOrder> {
    return answerData(() =>
      changeOrder(id, ['Paid', 'Shipped', 'Delivered'], (order) => {
        if (order.refunds.some((one) => one.id === refundId)) return {};
        if (amount > order.refundable) {
          throw refusal(409, 'RefundTooHigh', { refundable: order.refundable });
        }
        const event = newEvent('Refunded', 'Administrator', reason);
        const { administrator, createdAt } = event;
        const refundedAmount = order.refundedAmount + amount;
        return {
          refundedAmount,
          status: refundedAmount === order.total ? 'Refunded' : order.status,
          refunds: [
            ...order.refunds,
            {
              id: refundId,
              amount,
              reason,
              status: 'Succeeded',
              source: 'Admin',
              administrator,
              createdAt,
            },
          ],
          history: [...order.history, event],
        };
      }),
    );
  }

  refunds({ status, page, pageSize }: MoneyQuery<RefundStatus>): Observable<Page<RefundLine>> {
    return answerData(() => {
      const all = orders().flatMap(({ id, number, refunds }) =>
        refunds.map((refund) => ({ ...refund, orderId: id, orderNumber: number })),
      );
      return pageOf(
        all.filter((one) => !status || one.status === status),
        page,
        pageSize,
      );
    });
  }

  disputes({ status, page, pageSize }: MoneyQuery<string>): Observable<Page<Dispute>> {
    return answerData(() => {
      const all = orders().flatMap(({ disputes }) => disputes);
      return pageOf(
        all.filter((one) => !status || one.status === status),
        page,
        pageSize,
      );
    });
  }
}
