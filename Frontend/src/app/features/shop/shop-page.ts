import { Component, computed, inject, input } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { MatButton } from '@angular/material/button';
import { MatIcon } from '@angular/material/icon';
import { Router } from '@angular/router';
import { forkJoin } from 'rxjs';
import { CatalogApi } from '../../api/catalog-api';
import { links } from '../../core/links';
import { PageFocus } from '../../core/page-focus';
import { Screen } from '../../core/screen';
import { lastValue } from '../../shared/last-value';
import { Paginator } from '../../shared/paginator';
import { ProductCard } from '../../shared/product/product-card';
import { Sheets } from '../../shared/sheets';
import { showing } from '../../shared/showing';
import { LoadState } from '../../shared/states/load-state';
import { Loading } from '../../shared/states/loading';
import { StatePanel } from '../../shared/states/state-panel';
import { ChoiceLinks } from './choice-links';
import { FilterChips } from './filter-chips';
import { filterChoices } from './filter-choices';
import { FilterFields } from './filter-fields';
import { FilterSheet, FilterSheetData } from './filter-sheet';
import {
  changeOf,
  isFiltered,
  readQuery,
  ShopQuery,
  toProductQuery,
  withKnownNames,
  withoutFilters,
} from './shop-query';

/**
 * The products, by brand, type and what somebody searches for. The filters are a column where the screen is wide, fields in a
 * row on a tablet, and a sheet on a phone. What is chosen is in the address.
 */
@Component({
  selector: 'app-shop-page',
  imports: [
    ChoiceLinks,
    FilterChips,
    FilterFields,
    LoadState,
    Loading,
    MatButton,
    MatIcon,
    Paginator,
    ProductCard,
    StatePanel,
  ],
  templateUrl: './shop-page.html',
  styleUrl: './shop-page.scss',
})
export class ShopPage {
  private readonly api = inject(CatalogApi);
  private readonly router = inject(Router);
  private readonly sheets = inject(Sheets);
  private readonly pageFocus = inject(PageFocus);
  protected readonly screen = inject(Screen);

  // From the address
  readonly search = input<string>();
  readonly brand = input<string>();
  readonly type = input<string>();
  readonly sort = input<string>();
  readonly page = input<string>();

  protected readonly names = rxResource({
    stream: () => forkJoin({ brands: this.api.brands(), types: this.api.types() }),
  });
  private readonly knownNames = computed(() =>
    this.names.hasValue() ? this.names.value() : undefined,
  );
  protected readonly choices = computed(() => filterChoices(this.knownNames()));

  private readonly asked = computed(() =>
    readQuery({
      search: this.search(),
      brand: this.brand(),
      type: this.type(),
      sort: this.sort(),
      page: this.page(),
    }),
  );
  protected readonly query = computed<ShopQuery>(
    () => {
      const names = this.knownNames();
      return names ? withKnownNames(this.asked(), names) : this.asked();
    },
    // The names change nothing for most addresses, and the products are then not loaded a second time.
    { equal: (a, b) => JSON.stringify(a) === JSON.stringify(b) },
  );
  /** Only the names tell whether the brand or the type in the address is one of this shop. */
  protected readonly isWaiting = computed(
    () => this.names.isLoading() && !!(this.asked().brand || this.asked().type),
  );
  protected readonly products = rxResource({
    params: () => (this.isWaiting() ? undefined : toProductQuery(this.query())),
    stream: ({ params }) => this.api.products(params),
  });
  protected readonly list = lastValue(this.products);

  protected readonly isFiltered = computed(() => isFiltered(this.query()));
  protected readonly filterCount = computed(
    () => [this.query().brand, this.query().type].filter(Boolean).length,
  );
  /** There is nothing to filter. */
  protected readonly isEmptyShop = computed(() => this.list()?.total === 0 && !this.isFiltered());
  protected readonly heading = computed(() => {
    const { search } = this.query();
    if (search) return `Results for “${search}”`;
    return this.isFiltered() ? 'Products' : 'All products';
  });
  protected readonly count = computed(() => {
    const list = this.list();
    return list && list.total > 0 ? showing(list) : '';
  });

  protected choose(change: Parameters<typeof changeOf>[0]): void {
    this.open(changeOf(change));
  }

  /** The button that was pressed is gone afterwards, so the keyboard goes on at the heading. */
  protected remove(change: Record<string, string | null> = withoutFilters): void {
    this.open(change);
    this.pageFocus.focusPage();
  }

  /** Whatever kept the products away mostly kept the brands and types away as well. */
  protected loadMissingNames(): void {
    if (this.names.error()) this.names.reload();
  }

  protected openFilters(): void {
    const total = computed(() =>
      this.products.isLoading() || !this.list() ? undefined : this.list()?.total,
    );
    const data: FilterSheetData = { query: this.query, choices: this.choices, total };
    this.sheets.open(FilterSheet, { label: 'Filter and sort', from: 'bottom', data });
  }

  private open(queryParams: Record<string, string | null>): void {
    void this.router.navigate([links.shop], { queryParams, queryParamsHandling: 'merge' });
  }
}
