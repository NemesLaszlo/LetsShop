import { computed, effect, inject, Injectable, linkedSignal, untracked } from '@angular/core';
import { defer, Observable, tap } from 'rxjs';
import { BasketApi, BasketContent } from '../api/basket-api';
import { Session } from './session';

/**
 * The basket, once for the whole application, so that the count in the bar is right whoever changes it. Every request answers
 * with the whole basket. A login adds the basket of the visitor to that of the account and a logout starts with an empty one;
 * so both ask the server again.
 */
@Injectable({ providedIn: 'root' })
export class Basket {
  private readonly api = inject(BasketApi);
  private readonly session = inject(Session);
  private readonly current = linkedSignal<string | undefined, BasketContent | undefined>({
    source: this.session.userId,
    computation: () => undefined,
  });
  private asked = 0;
  private answered = 0;

  /** Undefined until the server has answered. */
  readonly content = this.current.asReadonly();
  /** How many pieces are in it. */
  readonly count = computed(() =>
    (this.current()?.items ?? []).reduce((sum, { quantity }) => sum + quantity, 0),
  );

  constructor() {
    effect(() => {
      this.session.userId();
      untracked(() => this.refresh());
    });
  }

  /** Asks again in the background, for example after an order took the items. Without an answer, the old count stays. */
  refresh(): void {
    this.load().subscribe({ error: () => undefined });
  }

  load(): Observable<BasketContent> {
    return this.follow(() => this.api.content());
  }

  add(productId: string, quantity = 1): Observable<BasketContent> {
    return this.follow(() => this.api.add(productId, quantity));
  }

  setQuantity(productId: string, quantity: number): Observable<BasketContent> {
    return this.follow(() => this.api.setQuantity(productId, quantity));
  }

  remove(productId: string): Observable<BasketContent> {
    return this.follow(() => this.api.remove(productId));
  }

  clear(): Observable<BasketContent> {
    return this.follow(() => this.api.clear());
  }

  /** Takes over the answer, unless a later request was answered before, or somebody else is signed in by then. */
  private follow(request: () => Observable<BasketContent>): Observable<BasketContent> {
    return defer(() => {
      const turn = ++this.asked;
      const userId = this.session.userId();
      return request().pipe(
        tap((content) => {
          if (turn < this.answered || userId !== this.session.userId()) return;
          this.answered = turn;
          this.current.set(content);
        }),
      );
    });
  }
}
