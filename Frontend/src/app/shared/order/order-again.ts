import { inject, Injectable } from '@angular/core';
import { Router } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { Order, OrdersApi } from '../../api/orders-api';
import { Basket } from '../../core/basket';
import { links } from '../../core/links';
import { Toasts } from '../toasts';

/** Puts the items of an order into the basket again and leads there, after a canceled order and "Back" from the payment. */
@Injectable({ providedIn: 'root' })
export class OrderAgain {
  private readonly orders = inject(OrdersApi);
  private readonly basket = inject(Basket);
  private readonly router = inject(Router);
  private readonly toasts = inject(Toasts);

  async run(order: Order): Promise<void> {
    await firstValueFrom(this.orders.toBasket(order.id), { defaultValue: undefined });
    const { items } = await firstValueFrom(this.basket.load());
    const isAllThere = order.items.every(({ productId, quantity }) =>
      items.some((item) => item.productId === productId && item.quantity >= quantity),
    );
    await this.router.navigateByUrl(links.basket);
    if (!isAllThere) this.toasts.done('The shop does not have all of the products any more');
  }
}
