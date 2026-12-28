import { inject, Injectable } from '@angular/core';
import { Router } from '@angular/router';
import { Basket } from '../../core/basket';
import { links } from '../../core/links';
import { OneAtATime } from '../../core/one-at-a-time';
import { Toasts } from '../toasts';

/** What every "Add to basket" button does. */
@Injectable({ providedIn: 'root' })
export class AddToBasket {
  private readonly basket = inject(Basket);
  private readonly router = inject(Router);
  private readonly toasts = inject(Toasts);
  private readonly once = new OneAtATime();

  run({ id, name }: { id: string; name: string }, quantity = 1): void {
    this.once
      .run(id, () => this.basket.add(id, quantity))
      .subscribe({
        next: () =>
          this.toasts.done(`${name} is in your basket`, {
            label: 'Open basket',
            run: () => void this.router.navigateByUrl(links.basket),
          }),
        error: (error: unknown) => this.toasts.failed(error),
      });
  }
}
