import { DestroyRef, inject, Injectable, OutputEmitterRef } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { ErrorCode } from '../../api/error-code';
import { Order, OrdersApi } from '../../api/orders-api';
import { toAppError } from '../../core/http/app-error';

/** How the last try ended for somebody who comes back from their bank: not paid, or nobody could find out. */
export type LastTry = 'none' | 'failed' | 'unknown';

/** The order is not what the page thinks: paid in another tab, canceled, or its time is over. */
const outdated: (ErrorCode | null)[] = ['OrderWrongStatus', 'PaymentInProgress', 'AmountTooSmall'];

/**
 * Gives the orders that the server answers with to the page. For the `providers` of a component: a payment goes on when
 * somebody leaves the page, and its answer then has nowhere to go.
 */
@Injectable()
export class PaymentAnswers {
  private readonly orders = inject(OrdersApi);
  private readonly component = inject(DestroyRef);

  ifStillHere(run: () => void): void {
    if (!this.component.destroyed) run();
  }

  give(changed: OutputEmitterRef<Order>, order: Order): void {
    this.ifStillHere(() => changed.emit(order));
  }

  /** After an error that means that the order has changed, loads it again. False for every other error. */
  async renew(changed: OutputEmitterRef<Order>, id: string, error: unknown): Promise<boolean> {
    if (!outdated.includes(toAppError(error).code)) return false;
    try {
      this.give(changed, await firstValueFrom(this.orders.order(id)));
      return true;
    } catch {
      // The first error says more than that this did not work either.
      return false;
    }
  }
}
