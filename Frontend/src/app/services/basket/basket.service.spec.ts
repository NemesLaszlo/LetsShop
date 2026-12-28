import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { Subject } from 'rxjs';
import { ToastService } from '@services/toast/toast.service';
import { BasketApi, BasketContent } from '../../api/basket-api';
import { Session } from '../../core/session';
import { BasketService } from './basket.service';

const withPieces = (...quantities: number[]) =>
  ({ items: quantities.map((quantity) => ({ quantity })), subtotal: 0 }) as BasketContent;

describe('BasketService', () => {
  const userId = signal<string | undefined>(undefined);
  const done = vi.fn<ToastService['done']>();
  const failed = vi.fn();
  let answers: Subject<BasketContent>[];
  let basketService: BasketService;

  const settled = () => new Promise((resolve) => setTimeout(resolve));

  beforeEach(() => {
    done.mockClear();
    failed.mockClear();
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
        { provide: ToastService, useValue: { done, failed } },
        { provide: BasketApi, useValue: { content: ask, add: ask, setQuantity: ask } },
      ],
    });
    basketService = TestBed.inject(BasketService);
    TestBed.tick();
  });

  it('counts the pieces', () => {
    expect(basketService.count()).toBe(0);
    answers[0].next(withPieces(2, 1));
    expect(basketService.count()).toBe(3);
  });

  it('asks again after a login and a logout, and shows nothing of the one before', () => {
    answers[0].next(withPieces(2));
    userId.set('anna');
    expect(basketService.count()).toBe(0);
    TestBed.tick();
    answers[1].next(withPieces(5));
    expect(basketService.count()).toBe(5);
    userId.set(undefined);
    TestBed.tick();
    expect(basketService.count()).toBe(0);
    expect(answers).toHaveLength(3);
  });

  it('ignores an answer that belongs to the person before', () => {
    userId.set('anna');
    answers[0].next(withPieces(2));
    expect(basketService.count()).toBe(0);
  });

  it('sends a change only after the one before it was answered', async () => {
    const added = vi.fn();
    basketService.setQuantity('p1', 1).subscribe();
    basketService.setQuantity('p2', 1).subscribe(added);
    await settled();
    expect(answers).toHaveLength(2);
    answers[1].next(withPieces(1));
    await settled();
    expect(answers).toHaveLength(3);
    answers[2].next(withPieces(1, 1));
    await settled();
    expect(added).toHaveBeenCalledExactlyOnceWith(withPieces(1, 1));
    expect(basketService.count()).toBe(2);
  });

  it('goes on after a change that failed, and tells only who asked for it', async () => {
    const failed = vi.fn();
    basketService.setQuantity('p1', 1).subscribe({ error: failed });
    basketService.setQuantity('p2', 1).subscribe();
    await settled();
    answers[1].error(new Error());
    await settled();
    expect(failed).toHaveBeenCalledOnce();
    answers[2].next(withPieces(1));
    expect(basketService.count()).toBe(1);
  });

  it('keeps the answer to the latest request, whichever arrives last', async () => {
    basketService.refresh();
    basketService.setQuantity('p2', 1).subscribe();
    await settled();
    answers[2].next(withPieces(1, 1));
    answers[1].next(withPieces(1));
    expect(basketService.count()).toBe(2);
  });

  it('says that a product was added, and leads to the basket', async () => {
    const adding = basketService.add({ id: 'p1', name: 'Watch Cap' }, 2);
    await settled();
    expect(done).not.toHaveBeenCalled();
    answers[1].next(withPieces(2));
    await adding;
    expect(done.mock.lastCall?.[0]).toBe('Watch Cap is in your basket');
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
    done.mock.lastCall?.[1]?.run();
    expect(navigate).toHaveBeenCalledExactlyOnceWith('/basket');
  });

  it('says why a product could not be added', async () => {
    const error = new Error();
    const adding = basketService.add({ id: 'p1', name: 'Watch Cap' });
    await settled();
    answers[1].error(error);
    await adding;
    expect(failed).toHaveBeenCalledExactlyOnceWith(error);
    expect(done).not.toHaveBeenCalled();
  });

  it('keeps the old count when the server does not answer', () => {
    answers[0].next(withPieces(2));
    basketService.refresh();
    answers[1].error(new Error());
    expect(basketService.count()).toBe(2);
  });
});
