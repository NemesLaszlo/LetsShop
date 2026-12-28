import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { goods } from '@services/api/demo/data/goods';
import { answerData, Kept, refusal, scenario } from '@services/api/demo/data/scenario';
import { BasketApi, BasketContent, BasketItem, maxProducts, maxQuantity } from '../basket-api';

export interface Line {
  productId: string;
  quantity: number;
}

const guest = 'guest';
/** The lines of everybody by the user name, and those of the visitor who is not signed in. */
const baskets = new Kept<Record<string, Line[]>>('baskets', () => {
  const { basket, user = guest } = scenario();
  const annas = [
    { productId: 'p1', quantity: 1 },
    { productId: 'p11', quantity: 2 },
  ];
  return { anna: annas, ...(basket && { [user]: basket }) };
});

/** What a visitor put in before the login moves to the account with the first request after it, as on the server. */
export function basketLines(): Line[] {
  const owner = scenario().user ?? guest;
  const before = baskets.value[guest] ?? [];
  if (owner !== guest && before.length > 0) {
    // What was put in last is left out when there is no room for everything.
    const own = before.reduce(withMore, baskets.value[owner] ?? []).slice(0, maxProducts);
    baskets.value = { ...baskets.value, [owner]: own, [guest]: [] };
  }
  return baskets.value[owner] ?? [];
}

export function setBasketLines(lines: Line[]): void {
  baskets.value = { ...baskets.value, [scenario().user ?? guest]: lines };
}

export function withMore(lines: Line[], { productId, quantity }: Line): Line[] {
  const known = lines.find((line) => line.productId === productId);
  if (!known) return [...lines, { productId, quantity }];
  const more = Math.min(known.quantity + quantity, maxQuantity);
  return lines.map((line) => (line === known ? { productId, quantity: more } : line));
}

export function basketContent(): BasketContent {
  const items = basketLines().flatMap<BasketItem>(({ productId, quantity }) => {
    const good = goods.value.find(({ id }) => id === productId);
    if (!good) return [];
    const { name, price, stock, isActive, pictureIds } = good;
    const problem = !isActive ? 'Unavailable' : quantity > stock ? 'LessInStock' : null;
    return {
      productId,
      name,
      unitPrice: price,
      pictureId: pictureIds[0] ?? null,
      quantity,
      lineTotal: price * quantity,
      available: stock,
      problem,
    };
  });
  return { items, subtotal: items.reduce((sum, { lineTotal }) => sum + lineTotal, 0) };
}

@Injectable()
export class DemoBasketApi extends BasketApi {
  content(): Observable<BasketContent> {
    return answerData(basketContent);
  }

  add(productId: string, quantity: number): Observable<BasketContent> {
    return this.put(productId, (before) => Math.min(before + quantity, maxQuantity));
  }

  setQuantity(productId: string, quantity: number): Observable<BasketContent> {
    return quantity === 0 ? this.remove(productId) : this.put(productId, () => quantity);
  }

  remove(productId: string): Observable<BasketContent> {
    return answerData(() => {
      setBasketLines(basketLines().filter((line) => line.productId !== productId));
      return basketContent();
    });
  }

  clear(): Observable<BasketContent> {
    return answerData(() => {
      setBasketLines([]);
      return basketContent();
    });
  }

  private put(productId: string, change: (before: number) => number): Observable<BasketContent> {
    return answerData(() => {
      const good = goods.value.find(({ id, isActive }) => id === productId && isActive);
      if (!good) throw refusal(404, 'ProductNotFound');
      const lines = basketLines();
      const known = lines.find((line) => line.productId === productId);
      const quantity = change(known?.quantity ?? 0);
      if (quantity > good.stock) {
        throw refusal(409, 'NotEnoughStock', { productId, available: good.stock });
      }
      if (!known && lines.length >= maxProducts) throw refusal(409, 'BasketFull');
      const line = { productId, quantity };
      setBasketLines(known ? lines.map((one) => (one === known ? line : one)) : [...lines, line]);
      return basketContent();
    });
  }
}
