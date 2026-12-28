import {
  booleanAttribute,
  Component,
  effect,
  input,
  linkedSignal,
  output,
  untracked,
} from '@angular/core';
import { form } from '@angular/forms/signals';
import { SelectField } from '../../shared/form/select-field';
import { FilterChoices } from './filter-choices';
import { ShopQuery, sorts } from './shop-query';

type Chosen = Pick<ShopQuery, 'brand' | 'type' | 'sort'>;

/** Brand, type and order as fields in a row, or only the order where the filters are in the column at the side. */
@Component({
  selector: 'app-filter-fields',
  imports: [SelectField],
  template: `
    @if (!onlySort()) {
      <app-select-field label="Brand" [choices]="choices().brands" [field]="form.brand" />
      <app-select-field label="Type" [choices]="choices().types" [field]="form.type" />
    }
    <app-select-field label="Sort by" [choices]="sorts" [field]="form.sort" />
  `,
  styles: `
    :host {
      display: grid;
      grid-auto-columns: minmax(0, 1fr);
      grid-auto-flow: column;
      gap: 0.75rem;
    }
  `,
})
export class FilterFields {
  readonly query = input.required<ShopQuery>();
  readonly choices = input.required<FilterChoices>();
  readonly onlySort = input(false, { transform: booleanAttribute });
  readonly changed = output<Chosen>();

  protected readonly sorts = sorts;
  /** Follows the address, also when somebody goes back. */
  private readonly chosen = linkedSignal<Chosen>(() => {
    const { brand, type, sort } = this.query();
    return { brand, type, sort };
  });
  protected readonly form = form(this.chosen);

  constructor() {
    effect(() => {
      const { brand, type, sort } = this.chosen();
      const before = untracked(this.query);
      if (brand !== before.brand || type !== before.type || sort !== before.sort) {
        this.changed.emit({ brand, type, sort });
      }
    });
  }
}
