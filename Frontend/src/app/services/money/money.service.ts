import { computed, inject, Injectable } from '@angular/core';
import { Currency, decimalText, formatMoney, parseMoney } from '@helpers/money';
import { AppInfo } from '../../core/app-info';

/** Amounts in the currency of the shop. Templates use the pipe `money`. */
@Injectable({ providedIn: 'root' })
export class MoneyService {
  private readonly appInfo = inject(AppInfo);

  readonly currency = computed<Currency>(() => {
    const { currency, currencyDigits } = this.appInfo.shop();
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
