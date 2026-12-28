import { inject, Pipe, PipeTransform } from '@angular/core';
import { Money } from '../core/money';

/** `{{ product.price | money }}` is "$429.00". The currency never changes while the application runs. */
@Pipe({ name: 'money' })
export class MoneyPipe implements PipeTransform {
  private readonly money = inject(Money);

  transform(amount: number): string {
    return this.money.format(amount);
  }
}
