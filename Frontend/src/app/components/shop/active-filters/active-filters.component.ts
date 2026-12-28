import { Component, computed, input, output } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { MatIcon } from '@angular/material/icon';
import { FilterChange, FilterChoices, noFilters, ShopQuery } from '@components/shop/shop-filter';

interface ActiveFilter {
  part: 'search' | 'brand' | 'type';
  label: string;
}

/** What is chosen, each with a cross to take it away, and "Reset" for all of it. */
@Component({
  selector: 'app-active-filters',
  imports: [MatButton, MatIcon],
  templateUrl: './active-filters.component.html',
  styleUrl: './active-filters.component.scss',
})
export class ActiveFiltersComponent {
  readonly query = input.required<ShopQuery>();
  readonly choices = input.required<FilterChoices>();
  readonly removed = output<FilterChange>();

  protected readonly noFilters = noFilters;
  protected readonly filters = computed(() => {
    const { search, brand, type } = this.query();
    const brandName = this.choices().brands.find(({ value }) => value === brand)?.label;
    const typeName = this.choices().types.find(({ value }) => value === type)?.label;

    const filters: ActiveFilter[] = [];
    if (search) filters.push({ part: 'search', label: `“${search}”` });
    // The names are missing while they are loading, and when that failed.
    if (brand && brandName) filters.push({ part: 'brand', label: brandName });
    if (type && typeName) filters.push({ part: 'type', label: typeName });
    return filters;
  });

  protected remove({ part }: ActiveFilter): void {
    this.removed.emit({ [part]: '' });
  }
}
