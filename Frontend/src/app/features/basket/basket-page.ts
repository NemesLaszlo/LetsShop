import { Component, inject } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { MatButton, MatIconButton } from '@angular/material/button';
import { MatIcon } from '@angular/material/icon';
import { RouterLink } from '@angular/router';
import { Observable } from 'rxjs';
import { Basket } from '../../core/basket';
import { links } from '../../core/links';
import { OneAtATime } from '../../core/one-at-a-time';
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
  private readonly toasts = inject(Toasts);
  private readonly once = new OneAtATime();
  protected readonly links = links;
  /** Only whether it could be loaded. The content is in `basket`, which every change updates. */
  protected readonly loaded = rxResource({ stream: () => this.basket.load() });

  protected setQuantity(productId: string, quantity: number): void {
    this.change(productId, () => this.basket.setQuantity(productId, quantity));
  }

  protected remove(productId: string): void {
    this.change(productId, () => this.basket.remove(productId));
  }

  private change(productId: string, request: () => Observable<unknown>): void {
    this.once
      .run(productId, request)
      .subscribe({ error: (error: unknown) => this.toasts.failed(error) });
  }
}
