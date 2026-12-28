import { computed, effect, inject, Injectable, linkedSignal, untracked } from '@angular/core';
import { Router } from '@angular/router';
import { defer, firstValueFrom, Observable, tap } from 'rxjs';
import { links } from '@constants/links';
import { ToastService } from '@services/toast/toast.service';
import { BasketApi, BasketContent } from '../../api/basket-api';
import { Session } from '../../core/session';

/**
 * The basket, once for the whole application, so that the count in the bar is right whoever changes it. Every request answers
 * with the whole basket. A login adds the basket of the visitor to that of the account and a logout starts with an empty one;
 * so both ask the server again.
 */
@Injectable({ providedIn: 'root' })
export class BasketService {
  private readonly basketApi = inject(BasketApi);
  private readonly router = inject(Router);
  private readonly session = inject(Session);
  private readonly toastService = inject(ToastService);

  /** Another user starts without the content of the one before. */
  private readonly current = linkedSignal<BasketContent | undefined>(() => {
    this.session.userId();
    return undefined;
  });
  /** Requests are numbered, so that an old answer does not replace a newer one. */
  private asked = 0;
  private answered = 0;
  /** The next change waits for it. */
  private lastChange: Promise<unknown> = Promise.resolve();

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

  /** What every "Add to basket" button does, with the message for the customer. */
  async add({ id, name }: { id: string; name: string }, quantity = 1): Promise<void> {
    try {
      await firstValueFrom(this.change(() => this.basketApi.add(id, quantity)));
      this.toastService.done(`${name} is in your basket`, {
        label: 'Open basket',
        run: () => void this.router.navigateByUrl(links.basket),
      });
    } catch (error) {
      this.toastService.failed(error);
    }
  }

  setQuantity(productId: string, quantity: number): Observable<BasketContent> {
    return this.change(() => this.basketApi.setQuantity(productId, quantity));
  }

  remove(productId: string): Observable<BasketContent> {
    return this.change(() => this.basketApi.remove(productId));
  }

  clear(): Observable<BasketContent> {
    return this.change(() => this.basketApi.clear());
  }

  load(): Observable<BasketContent> {
    return this.follow(() => this.basketApi.content());
  }

  /** Asks again in the background, for example after an order took the items. Without an answer, the old count stays. */
  refresh(): void {
    this.load().subscribe({ error: () => undefined });
  }

  /**
   * One after the other. A new visitor gets the cookie of the basket with the first answer: a second change that does not wait
   * for it would get a basket of its own, and one of the two products would be lost.
   */
  private change(request: () => Observable<BasketContent>): Observable<BasketContent> {
    return defer(() => {
      const answer = this.lastChange.then(() => firstValueFrom(this.follow(request)));
      // A change that failed does not stop the next one. Whoever asked for it hears of the error.
      this.lastChange = answer.catch(() => undefined);
      return answer;
    });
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
