import { HttpErrorResponse } from '@angular/common/http';
import { Observable, of, switchMap, throwError, timer } from 'rxjs';
import { Page } from '@services/api/page';
import { AppError, ErrorKind, toAppError } from '../../../../core/http/app-error';
import { SignInOptions } from '../../../../api/account-api';
import { PaymentMode } from '../../../../api/app-api';
import { ErrorCode } from '../../../../api/error-code';

/**
 * What the demo data should behave like. Tests and screenshots set it before the page starts:
 * `sessionStorage.setItem('letsshop.demo', JSON.stringify({ user: 'anna', empty: true }))`.
 */
export interface Scenario {
  /** The user name of who is signed in: "anna" is a customer, "mark" may do everything, the others are in people.ts. */
  user?: string;
  /** A new shop: no products, delivery methods, orders or addresses. */
  empty?: boolean;
  /** How many addresses are saved at the start. */
  addresses?: number;
  /** What is in the basket at the start, also more than the shop has. */
  basket?: { productId: string; quantity: number }[];
  /** The ids of products that are not sold any more. */
  switchedOff?: string[];
  /** Every request for data fails like this. */
  fail?: ErrorKind;
  /** Requests for data never end. */
  hang?: boolean;
  /** The server does not even say what the shop is called. */
  failStart?: boolean;
  /** Simulated payments, unless it says something else. */
  payments?: PaymentMode;
  options?: Partial<SignInOptions>;
}

const key = 'letsshop.demo';

export function scenario(): Scenario {
  return read<Scenario>(key) ?? {};
}

export function changeScenario(change: Partial<Scenario>): void {
  write(key, { ...scenario(), ...change });
}

/** Something that the demo remembers until the tab is closed, also when the page is loaded again. */
export class Kept<T> {
  private current: T | undefined;

  constructor(
    private readonly name: string,
    private readonly start: () => T,
  ) {}

  get value(): T {
    return (this.current ??= read<T>(`${key}.${this.name}`) ?? this.start());
  }
  set value(value: T) {
    this.current = value;
    write(`${key}.${this.name}`, value);
  }
}

/** A payment of the browser tests. Their stand-in for Stripe writes it, and the demo reads it as the server asks Stripe. */
export interface StripePayment {
  status: 'processing' | 'succeeded' | 'failed';
  error?: string;
  /** How often somebody tried. */
  tries: number;
}

/** The client secret of the payment for an order. The stand-in knows a payment by it. */
export const secretOf = (orderId: string) => `demo_${orderId}`;

export function stripePayment(orderId: string): StripePayment | undefined {
  return read<Record<string, StripePayment>>(`${key}.stripe`)?.[secretOf(orderId)];
}

const isoTime = /^\d{4}-\d{2}-\d{2}T[\d:.]+Z$/;

function read<T>(name: string): T | null {
  try {
    return JSON.parse(sessionStorage.getItem(name) ?? 'null', (_key, value: unknown) =>
      typeof value === 'string' && isoTime.test(value) ? new Date(value) : value,
    ) as T | null;
  } catch {
    return null;
  }
}

function write(name: string, value: unknown): void {
  try {
    sessionStorage.setItem(name, JSON.stringify(value));
  } catch {
    // Without a storage, a reload starts the demo again.
  }
}

/** Answers after a moment, like a server. `value` may throw a `refusal`. */
export function answer<T>(value: () => T): Observable<T> {
  return timer(150).pipe(switchMap(() => of(value())));
}

/** The same for data of the pages, which can also fail or never arrive. */
export function answerData<T>(value: () => T): Observable<T> {
  const { fail, hang } = scenario();
  if (hang) return new Observable<T>();
  if (fail) return timer(150).pipe(switchMap(() => throwError(() => new AppError(fail))));
  return answer(value);
}

/** An error as the server would send it, so that the pages show the same text as later. */
export function refusal(status: number, error: ErrorCode, details: object = {}): AppError {
  return toAppError(new HttpErrorResponse({ status, error: { error, details } }));
}

/** Cuts one page out of a list. */
export function pageOf<T>(all: T[], page: number, pageSize: number): Page<T> {
  const items = scenario().empty ? [] : all;
  return {
    items: items.slice((page - 1) * pageSize, page * pageSize),
    page,
    pageSize,
    total: items.length,
  };
}
