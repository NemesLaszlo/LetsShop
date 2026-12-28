import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Subject } from 'rxjs';
import { BasketApi, BasketContent } from '../api/basket-api';
import { Basket } from './basket';
import { Session } from './session';

const withPieces = (...quantities: number[]) =>
  ({ items: quantities.map((quantity) => ({ quantity })), subtotal: 0 }) as BasketContent;

describe('Basket', () => {
  const userId = signal<string | undefined>(undefined);
  let answers: Subject<BasketContent>[];
  let basket: Basket;

  beforeEach(() => {
    userId.set(undefined);
    answers = [];
    const ask = () => {
      const answer = new Subject<BasketContent>();
      answers.push(answer);
      return answer;
    };
    TestBed.configureTestingModule({
      providers: [
        { provide: Session, useValue: { userId } },
        { provide: BasketApi, useValue: { content: ask, add: ask, remove: ask } },
      ],
    });
    basket = TestBed.inject(Basket);
    TestBed.tick();
  });

  it('counts the pieces', () => {
    expect(basket.count()).toBe(0);
    answers[0].next(withPieces(2, 1));
    expect(basket.count()).toBe(3);
  });

  it('asks again after a login and a logout, and shows nothing of the one before', () => {
    answers[0].next(withPieces(2));
    userId.set('anna');
    expect(basket.count()).toBe(0);
    TestBed.tick();
    answers[1].next(withPieces(5));
    expect(basket.count()).toBe(5);
    userId.set(undefined);
    TestBed.tick();
    expect(basket.count()).toBe(0);
    expect(answers).toHaveLength(3);
  });

  it('ignores an answer that belongs to the person before', () => {
    userId.set('anna');
    answers[0].next(withPieces(2));
    expect(basket.count()).toBe(0);
  });

  it('keeps the answer to the latest request, whichever arrives last', () => {
    basket.add('p1').subscribe();
    basket.add('p2').subscribe();
    answers[2].next(withPieces(1, 1));
    answers[1].next(withPieces(1));
    expect(basket.count()).toBe(2);
  });

  it('keeps the old count when the server does not answer', () => {
    answers[0].next(withPieces(2));
    basket.refresh();
    answers[1].error(new Error());
    expect(basket.count()).toBe(2);
  });
});
