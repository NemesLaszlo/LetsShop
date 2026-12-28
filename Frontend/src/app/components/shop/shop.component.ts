import { Component, computed, inject, input } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { MatButton } from '@angular/material/button';
import { MatIcon } from '@angular/material/icon';
import { Router } from '@angular/router';
import { forkJoin } from 'rxjs';
import { EmptyStateComponent } from '@components/common/empty-state/empty-state.component';
import { LoadingComponent } from '@components/common/loading/loading.component';
import { PageStatusComponent } from '@components/common/page-status/page-status.component';
import { PaginatorComponent } from '@components/common/paginator/paginator.component';
import { ProductCardComponent } from '@components/common/product-card/product-card.component';
import { links } from '@constants/links';
import { lastValue } from '@helpers/last-value';
import { ProductsApiService } from '@services/api/products-api.service';
import { DialogService } from '@services/dialog/dialog.service';
import { PageFocusService } from '@services/page-focus/page-focus.service';
import { ScreenService } from '@services/screen/screen.service';
import { ActiveFiltersComponent } from './active-filters/active-filters.component';
import { FilterFieldsComponent } from './filter-fields/filter-fields.component';
import { FilterLinksComponent } from './filter-links/filter-links.component';
import { FilterSheetData } from './filter-sheet/filter-sheet-data';
import { FilterSheetComponent } from './filter-sheet/filter-sheet.component';
import {
  FilterChange,
  filterChoices,
  isFiltered,
  noFilters,
  readQuery,
  sameQuery,
  toProductQuery,
  toQueryParams,
  withKnownNames,
} from './shop-filter';

/**
 * The products, by brand, type and what somebody searches for. The filters are a column where the screen is wide, fields in a
 * row on a tablet, and a sheet on a phone. What is chosen is in the address.
 */
@Component({
  selector: 'app-shop',
  imports: [
    ActiveFiltersComponent,
    EmptyStateComponent,
    FilterFieldsComponent,
    FilterLinksComponent,
    LoadingComponent,
    MatButton,
    MatIcon,
    PageStatusComponent,
    PaginatorComponent,
    ProductCardComponent,
  ],
  templateUrl: './shop.component.html',
  styleUrl: './shop.component.scss',
})
export class ShopComponent {
  private readonly dialogService = inject(DialogService);
  private readonly pageFocusService = inject(PageFocusService);
  private readonly productsApiService = inject(ProductsApiService);
  private readonly router = inject(Router);
  protected readonly screenService = inject(ScreenService);

  /** From the address: /?search=glove&brand=b4&type=t3&sort=price&page=2 */
  readonly search = input<string>();
  readonly brand = input<string>();
  readonly type = input<string>();
  readonly sort = input<string>();
  readonly page = input<string>();

  /** The brands and types to choose from. */
  protected readonly names = rxResource({
    stream: () =>
      forkJoin({
        brands: this.productsApiService.brands(),
        types: this.productsApiService.types(),
      }),
  });
  protected readonly choices = computed(() =>
    filterChoices(this.names.hasValue() ? this.names.value() : undefined),
  );

  private readonly queryFromAddress = computed(() =>
    readQuery({
      search: this.search(),
      brand: this.brand(),
      type: this.type(),
      sort: this.sort(),
      page: this.page(),
    }),
  );
  /** The names change nothing for most addresses. With `sameQuery`, the products are then not loaded a second time. */
  protected readonly query = computed(
    () => {
      const query = this.queryFromAddress();
      return this.names.hasValue() ? withKnownNames(query, this.names.value()) : query;
    },
    { equal: sameQuery },
  );
  /** Only the names tell whether the brand or the type in the address is one of this shop. */
  protected readonly isWaitingForNames = computed(() => {
    const { brand, type } = this.queryFromAddress();
    return this.names.isLoading() && !!(brand || type);
  });

  protected readonly products = rxResource({
    params: () => (this.isWaitingForNames() ? undefined : toProductQuery(this.query())),
    stream: ({ params }) => this.productsApiService.list(params),
  });
  /** The products stay on the page while the next ones are loading. */
  protected readonly list = lastValue(this.products);

  protected readonly noFilters = noFilters;
  protected readonly isFiltered = computed(() => isFiltered(this.query()));
  /** There is nothing to filter. */
  protected readonly isEmptyShop = computed(() => this.list()?.total === 0 && !this.isFiltered());
  /** Without a connection, the products are missing as well, and their message is enough. */
  protected readonly areOnlyNamesMissing = computed(
    () => !!this.names.error() && !this.products.error(),
  );

  protected readonly heading = computed(() => {
    const { search } = this.query();
    if (search) return `Results for “${search}”`;
    return this.isFiltered() ? 'Products' : 'All products';
  });
  /** "Showing 13 to 18 of 18", or only how many there are when one page has room for all of them. */
  protected readonly count = computed(() => {
    const list = this.list();
    if (!list || list.total === 0) return '';
    const { page, pageSize, total } = list;
    const first = (page - 1) * pageSize + 1;
    const last = Math.min(page * pageSize, total);
    if (total === 1) return '1 result';
    // Past the last page, from which the paginator leads back, no product is shown.
    if (total <= pageSize || first > total) return `${total} results`;
    return `Showing ${first} to ${last} of ${total}`;
  });
  protected readonly filterLabel = computed(() => {
    const { brand, type } = this.query();
    const count = [brand, type].filter(Boolean).length;
    return count > 0 ? `Filter (${count})` : 'Filter';
  });
  protected readonly nothingFoundText = computed(() =>
    this.query().search
      ? 'Try a shorter word, or fewer filters.'
      : 'No product has both this brand and this type.',
  );

  /** Undefined while the products of a new choice are loading. */
  private readonly loadedTotal = computed(() =>
    this.products.isLoading() ? undefined : this.list()?.total,
  );

  /** The new choice goes into the address, and the products follow it from there. */
  protected async changeFilter(change: FilterChange): Promise<void> {
    await this.router.navigate([links.shop], {
      queryParams: toQueryParams(change),
      queryParamsHandling: 'merge',
    });
  }

  protected async removeFilter(change: FilterChange): Promise<void> {
    await this.changeFilter(change);
    // The button that was pressed is gone, so the keyboard goes on at the heading.
    this.pageFocusService.focusPage();
  }

  protected openFilters(): void {
    const data: FilterSheetData = {
      query: this.query,
      choices: this.choices,
      total: this.loadedTotal,
    };
    this.dialogService.openSheet(FilterSheetComponent, {
      label: 'Filter and sort',
      from: 'bottom',
      data,
    });
  }

  /** Whatever kept the products away mostly kept the brands and types away as well. */
  protected loadMissingNames(): void {
    if (this.names.error()) this.names.reload();
  }
}
