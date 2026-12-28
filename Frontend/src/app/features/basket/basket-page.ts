import { Component, computed, inject } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { MatButton, MatIconButton } from '@angular/material/button';
import { MatIcon } from '@angular/material/icon';
import { RouterLink } from '@angular/router';
import { Observable, tap } from 'rxjs';
import { BasketItem } from '../../api/basket-api';
import { Basket } from '../../core/basket';
import { links } from '../../core/links';
import { OneAtATime } from '../../core/one-at-a-time';
import { PageFocus } from '../../core/page-focus';
import { Screen } from '../../core/screen';
import { MoneyPipe } from '../../shared/money-pipe';
import { OrderTotals } from '../../shared/order/order-totals';
import { ProductPicture } from '../../shared/product/product-picture';
import { Quantity } from '../../shared/product/quantity';
import { LoadState } from '../../shared/states/load-state';
import { StatePanel } from '../../shared/states/state-panel';
import { Toasts } from '../../shared/toasts';

@Component({
  selector: 'app-basket-page',
  imports: [
    LoadState,
    MatButton,
    MatIcon,
    MatIconButton,
    MoneyPipe,
    OrderTotals,
    ProductPicture,
    Quantity,
    RouterLink,
    StatePanel,
  ],
  templateUrl: './basket-page.html',
  styleUrl: './basket-page.scss',
})
export class BasketPage {
  protected readonly basket = inject(Basket);
  protected readonly screen = inject(Screen);
  private readonly pageFocus = inject(PageFocus);
  private readonly toasts = inject(Toasts);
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
