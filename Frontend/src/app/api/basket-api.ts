import { Observable } from 'rxjs';

/** `LessInStock`: fewer than wanted are left. `Unavailable`: the product is not sold any more. */
export type BasketProblem = 'LessInStock' | 'Unavailable';

export interface BasketItem {
  productId: string;
  name: string;
  unitPrice: number;
  pictureId: string | null;
  quantity: number;
  lineTotal: number;
  /** How many are in stock. */
  available: number;
  problem: BasketProblem | null;
}

export interface BasketContent {
  items: BasketItem[];
  subtotal: number;
}

/** The most of one product in a basket. */
export const maxQuantity = 99;
/** The most different products in a basket. */
export const maxProducts = 50;

/** The basket of the session or of the visitor. Pages use `Basket` in core/basket.ts, which keeps the count in the bar right. */
export abstract class BasketApi {
  abstract content(): Observable<BasketContent>;
  /** Adds to what is there. */
  abstract add(productId: string, quantity: number): Observable<BasketContent>;
  /** Adds the product when it is not there, and removes it with 0. */
  abstract setQuantity(productId: string, quantity: number): Observable<BasketContent>;
  abstract remove(productId: string): Observable<BasketContent>;
  abstract clear(): Observable<BasketContent>;
}
