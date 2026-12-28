import { HttpRequest } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { map, Observable } from 'rxjs';
import { ApiService } from '@services/api/api.service';
import { dateOrNull, part, toPage } from '@services/api/convert';
import { AdminOrderDto, AdminRefundDto, DisputeDto } from '@services/api/generated';
import {
  adminDisputesSearchRequest,
  adminOrdersAddNoteRequest,
  adminOrdersCancelRequest,
  adminOrdersCorrectTrackingRequest,
  adminOrdersDeliverRequest,
  adminOrdersGetRequest,
  adminOrdersSearchRequest,
  adminOrdersShipRequest,
  adminPaymentsSyncRequest,
  adminRefundsCreateRequest,
  adminRefundsSearchRequest,
} from '@services/api/generated/@angular/common.gen';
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
import { toOrder } from '../orders';

/** Keeps what else a refund has, such as the number of its order in a list. */
function toRefund<T extends AdminRefundDto>(dto: T) {
  return {
    ...dto,
    administrator: dto.administrator ?? null,
    createdAt: new Date(dto.createdAt),
  };
}

function toDispute(dto: DisputeDto): Dispute {
  return { ...dto, dueBy: dateOrNull(dto.dueBy), createdAt: new Date(dto.createdAt) };
}

function toAdminOrder(dto: AdminOrderDto): AdminOrder {
  return {
    ...toOrder(dto),
    buyer: dto.buyer,
    refunds: dto.refunds.map((refund) => toRefund(refund)),
    disputes: dto.disputes.map(toDispute),
    history: dto.history.map((event) => ({
      ...event,
      note: event.note ?? null,
      administrator: event.administrator ?? null,
      createdAt: new Date(event.createdAt),
    })),
    isLive: dto.isLive ?? null,
    refundable: dto.refundable,
    openAttention: dto.openAttention.map((one) => ({
      ...one,
      createdAt: new Date(one.createdAt),
    })),
    paymentUrl: dto.paymentUrl ?? null,
  };
}

@Injectable()
export class ServerAdminOrdersApi extends AdminOrdersApi {
  private readonly server = inject(ApiService);

  search(query: AdminOrderQuery): Observable<Page<AdminOrder>> {
    const { status: Status, attention: Attention, search: Search } = query;
    return this.server
      .send(adminOrdersSearchRequest({ query: { Status, Attention, Search, ...part(query) } }))
      .pipe(map((answer) => toPage(answer, query, toAdminOrder)));
  }

  order(id: string): Observable<AdminOrder> {
    return this.answer(adminOrdersGetRequest({ path: { id } }));
  }

  ship(id: string, trackingNumber: string | null): Observable<AdminOrder> {
    return this.answer(adminOrdersShipRequest({ path: { id }, body: { trackingNumber } }));
  }

  correctTracking(id: string, trackingNumber: string | null): Observable<AdminOrder> {
    const body = { trackingNumber };
    return this.answer(adminOrdersCorrectTrackingRequest({ path: { id }, body }));
  }

  deliver(id: string): Observable<AdminOrder> {
    return this.answer(adminOrdersDeliverRequest({ path: { id } }));
  }

  cancel(id: string): Observable<AdminOrder> {
    return this.answer(adminOrdersCancelRequest({ path: { id } }));
  }

  addNote(id: string, text: string, clearAttentionUpTo: string | null): Observable<AdminOrder> {
    const body = { text, clearAttentionUpTo };
    return this.answer(adminOrdersAddNoteRequest({ path: { id }, body }));
  }

  sync(id: string): Observable<AdminOrder> {
    return this.answer(adminPaymentsSyncRequest({ path: { id } }));
  }

  refund(id: string, refund: NewRefund): Observable<AdminOrder> {
    return this.answer(adminRefundsCreateRequest({ path: { id }, body: refund }));
  }

  refunds(query: MoneyQuery<RefundStatus>): Observable<Page<RefundLine>> {
    return this.server
      .send(adminRefundsSearchRequest({ query: { Status: query.status, ...part(query) } }))
      .pipe(map((answer) => toPage(answer, query, (dto): RefundLine => toRefund(dto))));
  }

  disputes(query: MoneyQuery<string>): Observable<Page<Dispute>> {
    return this.server
      .send(adminDisputesSearchRequest({ query: { Status: query.status, ...part(query) } }))
      .pipe(map((answer) => toPage(answer, query, toDispute)));
  }

  private answer(request: HttpRequest<AdminOrderDto>): Observable<AdminOrder> {
    return this.server.send(request).pipe(map(toAdminOrder));
  }
}
