import {
  booleanAttribute,
  Component,
  computed,
  Directive,
  input,
  ViewEncapsulation,
} from '@angular/core';

// A table that becomes a list of cards on a phone, where columns do not fit next to each other:
//
//     <table appCards label="Your orders">
//       <thead>
//         <tr appRow><th appColumn>Order</th><th appColumn end from="turned">Total</th></tr>
//       </thead>
//       <tbody>
//         <tr appRow>
//           <td appCell main><a class="row-link" [routerLink]="…">100027</a></td>
//           <td appCell="Total" end from="turned">$12.00</td>
//         </tr>
//       </tbody>
//     </table>
//
// `main` is the heading of the card, `end` aligns numbers to the right, `actions` is for the buttons of a row, and `from`
// leaves a column out on a tablet ("turned": from the tablet turned sideways, "desktop": only there). A card on a phone
// shows every cell. A `row-link` makes the whole row lead to its page. The roles are written out, because Safari forgets
// that something is a table as soon as the style sheet gives it another layout.

type From = 'turned' | 'desktop';

@Component({
  // eslint-disable-next-line @angular-eslint/component-selector -- a table has to stay a table for a screen reader
  selector: 'table[appCards]',
  template: '<ng-content />',
  styleUrl: './card-table.scss',
  encapsulation: ViewEncapsulation.None,
  host: { class: 'card-table', role: 'table', '[attr.aria-label]': 'label()' },
})
export class CardTable {
  readonly label = input.required<string>();
}

@Directive({ selector: '[appRow]', host: { role: 'row' } })
export class CardRow {}

@Directive({
  selector: '[appColumn]',
  host: { role: 'columnheader', '[class.end]': 'end()', '[attr.data-from]': 'from()' },
})
export class CardColumn {
  readonly end = input(false, { transform: booleanAttribute });
  readonly from = input<From>();
}

@Directive({
  selector: '[appCell]',
  host: {
    role: 'cell',
    '[class.main]': 'main()',
    '[class.end]': 'end()',
    '[class.actions]': 'actions()',
    '[attr.data-from]': 'from()',
    '[attr.data-label]': 'name()',
  },
})
export class CardCell {
  /** The name of the column. A card shows it in front of the value. */
  readonly label = input('', { alias: 'appCell' });
  readonly main = input(false, { transform: booleanAttribute });
  readonly end = input(false, { transform: booleanAttribute });
  readonly actions = input(false, { transform: booleanAttribute });
  readonly from = input<From>();
  protected readonly name = computed(() => this.label() || null);
}

/** For `imports`. */
export const cardTable = [CardTable, CardRow, CardColumn, CardCell] as const;
