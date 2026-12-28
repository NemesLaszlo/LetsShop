import { computed, inject, Injectable } from '@angular/core';
import { AppInfo } from './app-info';

// An amount is a whole number in the smallest unit of its currency: 1099 is $10.99 and ¥1,099. No amount is ever a number
// with a fraction, because 0.1 + 0.2 is not 0.3 there.

export interface Currency {
  /** Such as "usd". */
  code: string;
  /** How many digits stand behind the decimal point: 2 for most, 0 for the yen, 3 for the Kuwaiti dinar. */
  digits: number;
}

/** The highest amount that Stripe takes. */
export const maxAmount = 99_999_999;

/** "10.99" for 1099 with two digits. */
export function decimalText(amount: number, digits: number): string {
  const text = String(Math.abs(amount)).padStart(digits + 1, '0');
  const whole = text.slice(0, text.length - digits);
  const sign = amount < 0 ? '-' : '';
  return digits === 0 ? sign + whole : `${sign}${whole}.${text.slice(-digits)}`;
}

/** "$1,234.50" */
export function formatMoney(amount: number, { code, digits }: Currency): string {
  const format = new Intl.NumberFormat('en-US', {
    style: 'currency',
    currency: code,
    minimumFractionDigits: digits,
    maximumFractionDigits: digits,
  });
  // The text is formatted digit by digit. The type of TypeScript 6 for this target does not know yet that it may be one.
  return format.format(decimalText(amount, digits) as unknown as number);
}

/**
 * Reads what somebody typed: "1234.5", "1,234.50" and ".5". Null for everything else. "12,50" is refused and not guessed:
 * it is 12.50 for one half of the world and a mistake for the other.
 */
export function parseMoney(text: string, digits: number): number | null {
  const parts = /^(\d{1,3}(?:,\d{3})+|\d*)(?:\.(\d*))?$/.exec(text.trim());
  const [whole, fraction] = [parts?.[1].replaceAll(',', '') ?? '', parts?.[2] ?? ''];
  if (!whole && !fraction) return null;
  if (fraction.length > digits) return null;
  const amount = Number(whole + fraction.padEnd(digits, '0'));
  return Number.isSafeInteger(amount) ? amount : null;
}

/** Amounts in the currency of the shop. Templates use the pipe `money`. */
@Injectable({ providedIn: 'root' })
export class Money {
  private readonly info = inject(AppInfo);
  readonly currency = computed<Currency>(() => {
    const { currency, currencyDigits } = this.info.shop();
    return { code: currency, digits: currencyDigits };
  });

  format(amount: number): string {
    return formatMoney(amount, this.currency());
  }

  /** For a field: "1234.50". */
  text(amount: number): string {
    return decimalText(amount, this.currency().digits);
  }

  parse(text: string): number | null {
    return parseMoney(text, this.currency().digits);
  }
}
