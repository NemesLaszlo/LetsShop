import { inject, Pipe, PipeTransform } from '@angular/core';
import { MoneyService } from '@services/money/money.service';

/** `{{ product.price | money }}` is "$429.00". The currency never changes while the application runs. */
@Pipe({ name: 'money' })
export class MoneyPipe implements PipeTransform {
  private readonly moneyService = inject(MoneyService);

  transform(amount: number): string {
    return this.moneyService.format(amount);
  }
}
