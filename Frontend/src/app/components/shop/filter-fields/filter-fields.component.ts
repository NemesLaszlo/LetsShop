import { booleanAttribute, Component, input, output } from '@angular/core';
import { MatFormField, MatLabel } from '@angular/material/form-field';
import { MatOption, MatSelect } from '@angular/material/select';
import { FilterChange, FilterChoices, ShopQuery, sorts } from '@components/shop/shop-filter';

/** Brand, type and order as fields in a row, or only the order where the filters are in the column at the side. */
@Component({
  selector: 'app-filter-fields',
  imports: [MatFormField, MatLabel, MatOption, MatSelect],
  templateUrl: './filter-fields.component.html',
  styleUrl: './filter-fields.component.scss',
})
export class FilterFieldsComponent {
  readonly query = input.required<ShopQuery>();
  readonly choices = input.required<FilterChoices>();
  readonly onlySort = input(false, { transform: booleanAttribute });
  readonly changed = output<FilterChange>();

  protected readonly sorts = sorts;
}
