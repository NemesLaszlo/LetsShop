import { Component, computed, inject } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { MatButton, MatIconButton } from '@angular/material/button';
import { MatIcon } from '@angular/material/icon';
import { RouterLink } from '@angular/router';
import { Observable, tap } from 'rxjs';
import { EmptyStateComponent } from '@components/common/empty-state/empty-state.component';
import { PageStatusComponent } from '@components/common/page-status/page-status.component';
import { ProductPictureComponent } from '@components/common/product-picture/product-picture.component';
import { QuantityComponent } from '@components/common/quantity/quantity.component';
import { links } from '@constants/links';
import { MoneyPipe } from '@pipes/money.pipe';
import { BasketService } from '@services/basket/basket.service';
import { PageFocusService } from '@services/page-focus/page-focus.service';
import { ScreenService } from '@services/screen/screen.service';
import { ToastService } from '@services/toast/toast.service';
import { BasketItem } from '../../api/basket-api';
import { OneAtATime } from '../../core/one-at-a-time';
import { OrderTotals } from '../../shared/order/order-totals';

@Component({
  selector: 'app-basket-page',
  imports: [
    PageStatusComponent,
    MatButton,
    MatIcon,
    MatIconButton,
    MoneyPipe,
    OrderTotals,
    ProductPictureComponent,
    QuantityComponent,
    RouterLink,
    EmptyStateComponent,
  ],
  templateUrl: './basket-page.html',
  styleUrl: './basket-page.scss',
})
export class BasketPage {
  protected readonly basket = inject(BasketService);
  protected readonly screen = inject(ScreenService);
  private readonly pageFocus = inject(PageFocusService);
  private readonly toasts = inject(ToastService);
  private readonly once = new OneAtATime();
  protected readonly links = links;
  /** Only whether it could be loaded. The content is in `basket`, which every change updates. */
  protected readonly loaded = rxResource({ stream: () => this.basket.load() });
  /** The server takes no order until each of them is changed. */
  protected readonly hasProblem = computed(
    () => this.basket.content()?.items.some(({ problem }) => problem !== null) ?? false,
  );

  protected canBeBought({ problem, available }: BasketItem): boolean {
    return problem !== 'Unavailable' && available > 0;
  }

  protected problemOf(item: BasketItem): string {
    if (item.problem === 'Unavailable') return 'Not sold any more';
    if (item.problem === null) return '';
    return item.available === 0 ? 'Sold out' : `Only ${item.available} in stock`;
  }

  protected setQuantity(productId: string, quantity: number): void {
    this.change(productId, () => this.basket.setQuantity(productId, quantity));
  }

  protected remove(productId: string): void {
    // The button is gone with its row, so the keyboard goes on at the heading.
    this.change(productId, () =>
      this.basket.remove(productId).pipe(tap(() => this.pageFocus.focusPage())),
    );
  }

  private change(productId: string, request: () => Observable<unknown>): void {
    this.once
      .run(productId, request)
      .subscribe({ error: (error: unknown) => this.toasts.failed(error) });
  }
}
