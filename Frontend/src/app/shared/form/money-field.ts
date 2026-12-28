import { Component, computed, inject, input } from '@angular/core';
import { FieldTree, FormField, SchemaPath, validate } from '@angular/forms/signals';
import { MatError, MatFormField, MatHint, MatLabel } from '@angular/material/form-field';
import { MatInput } from '@angular/material/input';
import { maxAmount } from '@helpers/money';
import { MoneyService } from '@services/money/money.service';
import { errorText } from './error-text';

/**
 * The rule for a `MoneyField`: an amount in the currency of the shop, from `min` to `max` in the smallest unit.
 *
 *     form(model, (path) => amount(path.price, this.money, { min: 1 }))
 */
export function amount(
  path: SchemaPath<string>,
  money: MoneyService,
  { min = 0, max = maxAmount }: { min?: number; max?: number } = {},
): void {
  validate(path, ({ value }) => {
    const typed = money.parse(value());
    if (typed === null) {
      return { kind: 'amount', message: `Enter an amount like ${money.text(123456)}.` };
    }
    if (typed < min) return { kind: 'min', message: `Enter at least ${money.format(min)}.` };
    if (typed > max) return { kind: 'max', message: `Enter at most ${money.format(max)}.` };
    return undefined;
  });
}

/**
 * An amount of money as it is typed. The model has the text, such as "12.5"; `MoneyService.parse` makes the whole number for the
 * server and `MoneyService.text` the text of an amount. The rule is `amount`.
 */
@Component({
  selector: 'app-money-field',
  imports: [FormField, MatError, MatFormField, MatHint, MatInput, MatLabel],
  template: `
    <mat-form-field appearance="outline" subscriptSizing="dynamic" hideRequiredMarker>
      <mat-label>{{ label() }} ({{ code() }})</mat-label>
      <input matInput inputmode="decimal" autocomplete="off" [formField]="field()" />
      @if (hint()) {
        <mat-hint>{{ hint() }}</mat-hint>
      }
      <mat-error>{{ error() }}</mat-error>
    </mat-form-field>
  `,
})
export class MoneyField {
  private readonly money = inject(MoneyService);
  readonly field = input.required<FieldTree<string>>();
  readonly label = input.required<string>();
  readonly hint = input<string>();
  protected readonly code = computed(() => this.money.currency().code.toUpperCase());
  protected readonly error = computed(() => errorText([this.field()()], 'Enter an amount.'));
}
