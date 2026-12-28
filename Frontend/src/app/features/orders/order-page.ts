import { DatePipe } from '@angular/common';
import { afterNextRender, Component, computed, effect, inject, input, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { MatButton } from '@angular/material/button';
import { ActivatedRoute, Router } from '@angular/router';
import { catchError, firstValueFrom, Observable, tap } from 'rxjs';
import { PageStatusComponent } from '@components/common/page-status/page-status.component';
import { MoneyPipe } from '@pipes/money.pipe';
import { PageTitleService } from '@services/app/page-title.service';
import { DialogService } from '@services/dialog/dialog.service';
import { ToastService } from '@services/toast/toast.service';
import { Order, OrdersApi, OrderStatus, RefundStatus } from '../../api/orders-api';
import { AppInfo } from '../../core/app-info';
import { AddressText } from '../../shared/address/address-text';
import { OrderAgain } from '../../shared/order/order-again';
import { OrderStatusText } from '../../shared/order/order-status';
import { OrderSummary } from '../../shared/order/order-summary';
import { LastTry } from '../../shared/payment-form/payment-answers';
import { PaymentForm } from '../../shared/payment-form/payment-form';

/** What Stripe adds to the address when it leads back from a payment. */
const added = ['payment_intent', 'payment_intent_client_secret', 'redirect_status'];

/** One order of the signed-in customer. Links in emails lead here, and so does Stripe after a payment at a bank. */
@Component({
  selector: 'app-order-page',
  imports: [
    AddressText,
    DatePipe,
    PageStatusComponent,
    MatButton,
    MoneyPipe,
    OrderStatusText,
    OrderSummary,
    PaymentForm,
  ],
  templateUrl: './order-page.html',
  styleUrl: './order-page.scss',
})
export class OrderPage {
  private readonly api = inject(OrdersApi);
  private readonly dialogService = inject(DialogService);
  private readonly again = inject(OrderAgain);
  private readonly toasts = inject(ToastService);
  private readonly comesBack = inject(ActivatedRoute).snapshot.queryParamMap.has(added[0]);

  /** From the address */
  readonly id = input.required<string>();
  protected readonly contact = inject(AppInfo).shop().links.contact;
  protected readonly lastTry = signal<LastTry>('none');
  protected readonly isPaying = signal(false);
  protected readonly isWorking = signal(false);

  protected readonly order = rxResource({
    params: () => this.id(),
    stream: ({ params }) => this.load(params),
  });
  protected readonly title = computed(() =>
    this.order.hasValue() ? `Order ${this.order.value().number}` : 'Order',
  );

  protected readonly texts: Record<OrderStatus, string> = {
    PendingPayment: '',
    Paid: 'Thank you for your order. It is paid, and we are getting it ready.',
    Shipped: 'Your order is on its way.',
    Delivered: 'Your order has arrived.',
    Canceled: 'This order was canceled. You can put its products into your basket again.',
    Refunded: 'This order was paid back.',
  };
  protected readonly paidTooLate =
    'Your payment arrived after this order was canceled, so you get your money back.';
  protected readonly refundTexts: Record<RefundStatus, string> = {
    Pending: 'On its way',
    Succeeded: 'Paid back',
    Failed: 'Did not arrive. The shop takes care of it.',
  };

  constructor() {
    const pageTitle = inject(PageTitleService);
    const router = inject(Router);
    effect(() => pageTitle.set(this.title()));
    if (this.comesBack) {
      // The secret must not stay in the address, and a reload must not ask again. The page is still opening until it is drawn.
      afterNextRender(
        () =>
          void router.navigate([], {
            queryParams: Object.fromEntries(added.map((name) => [name, null])),
            queryParamsHandling: 'merge',
            replaceUrl: true,
          }),
      );
    }
  }

  protected isPaidTooLate({ status, refunds }: Order): boolean {
    return status === 'Canceled' && refunds.length > 0;
  }

  protected async cancel({ id }: Order): Promise<void> {
    const isSure = await this.dialogService.confirm({
      title: 'Cancel this order?',
      text: 'You are not charged, and the products go back to the shop.',
      confirm: 'Cancel order',
      cancel: 'Keep order',
      danger: true,
    });
    if (!isSure) return;
    await this.work(async () => {
      this.order.set(await firstValueFrom(this.api.cancel(id)));
      this.toasts.done('Your order was canceled');
    });
  }

  protected orderAgain(order: Order): Promise<void> {
    return this.work(() => this.again.run(order));
  }

  private async work(run: () => Promise<void>): Promise<void> {
    if (this.isWorking() || this.isPaying()) return;
    this.isWorking.set(true);
    try {
      await run();
    } catch (error) {
      this.toasts.failed(error);
      // It may have changed in the meantime.
      this.order.reload();
    } finally {
      this.isWorking.set(false);
    }
  }

  /** After a payment at a bank, the server asks Stripe first. Whatever the address says about the payment does not count. */
  private load(id: string): Observable<Order> {
    if (!this.comesBack || this.lastTry() !== 'none') return this.api.order(id);
    return this.api.refreshPayment(id).pipe(
      tap(() => this.lastTry.set('failed')),
      catchError(() => {
        this.lastTry.set('unknown');
        return this.api.order(id);
      }),
    );
  }
}
