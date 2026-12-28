import { computed, effect, inject, Injectable, linkedSignal, untracked } from '@angular/core';
import { catchError, concatMap, defer, EMPTY, Observable, ReplaySubject, Subject, tap } from 'rxjs';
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
  private readonly changes = new Subject<Observable<unknown>>();
  private asked = 0;
  private answered = 0;

  /** Undefined until the server has answered. */
  readonly content = this.current.asReadonly();
  /** How many pieces are in it. */
  readonly count = computed(() =>
    (this.current()?.items ?? []).reduce((sum, { quantity }) => sum + quantity, 0),
  );

  constructor() {
    this.changes.pipe(concatMap((change) => change.pipe(catchError(() => EMPTY)))).subscribe();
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
    return this.change(() => this.api.add(productId, quantity));
  }

  setQuantity(productId: string, quantity: number): Observable<BasketContent> {
    return this.change(() => this.api.setQuantity(productId, quantity));
  }

  remove(productId: string): Observable<BasketContent> {
    return this.change(() => this.api.remove(productId));
  }

  clear(): Observable<BasketContent> {
    return this.change(() => this.api.clear());
  }

  /**
   * One after the other. A new visitor gets the cookie of the basket with the first answer: a second change that does not wait
   * for it would get a basket of its own, and one of the two products would be lost.
   */
  private change(request: () => Observable<BasketContent>): Observable<BasketContent> {
    return defer(() => {
      const answer = new ReplaySubject<BasketContent>(1);
      const turn = defer(() => {
        this.follow(request).subscribe(answer);
        return answer;
      });
      this.changes.next(turn);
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
