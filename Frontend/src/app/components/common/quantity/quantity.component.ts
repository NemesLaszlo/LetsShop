import { Component, computed, input, output } from '@angular/core';
import { MatIconButton } from '@angular/material/button';
import { MatIcon } from '@angular/material/icon';
import { maxQuantity } from '../../../api/basket-api';

/**
 * How many of a product: fewer, the number, more. It shows `value` and only reports what was pressed, so that a number which
 * the server refuses is never on the page.
 */
@Component({
  selector: 'app-quantity',
  imports: [MatIcon, MatIconButton],
  templateUrl: './quantity.component.html',
  styleUrl: './quantity.component.scss',
})
export class QuantityComponent {
  /** The product, for the names of the buttons. */
  readonly name = input.required<string>();
  readonly value = input.required<number>();
  /** How many are in stock, when that is known. */
  readonly max = input<number | null>(null);
  readonly changed = output<number>();

  protected readonly limit = computed(() => Math.min(this.max() ?? maxQuantity, maxQuantity));
  /** One less, or at once what is in stock when that is even less. */
  protected readonly fewer = computed(() => Math.min(this.value() - 1, this.limit()));

  /** The buttons keep the focus at the ends, so they can still be pressed there. */
  protected change(quantity: number): void {
    if (quantity >= 1 && quantity <= this.limit()) this.changed.emit(quantity);
  }
}
