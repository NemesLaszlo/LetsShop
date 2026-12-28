import { Component, computed, inject, input } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { MatButton } from '@angular/material/button';
import { RouterLink } from '@angular/router';
import { CatalogApi, ProductQuery } from '../../api/catalog-api';
import { numberIn } from '../../core/number-in';
import { lastValue } from '../../shared/last-value';
import { Paginator } from '../../shared/paginator';
import { ProductCard } from '../../shared/product/product-card';
import { showing } from '../../shared/showing';
import { LoadState } from '../../shared/states/load-state';
import { StatePanel } from '../../shared/states/state-panel';

/** Fills the last row with two, three and four products next to each other. */
const pageSize = 12;

/** All products, or those that the search in the bar finds. */
@Component({
  selector: 'app-shop-page',
  imports: [LoadState, MatButton, Paginator, ProductCard, RouterLink, StatePanel],
  templateUrl: './shop-page.html',
  styleUrl: './shop-page.scss',
})
export class ShopPage {
  private readonly api = inject(CatalogApi);
  // From the address
  readonly search = input<string>();
  readonly page = input<string>();

  protected readonly pageSize = pageSize;
  protected readonly pageNumber = computed(() =>
    numberIn(this.page(), 1, Number.MAX_SAFE_INTEGER, 1),
  );
  private readonly query = computed<ProductQuery>(() => ({
    search: this.search(),
    orderBy: 'Name',
    ascending: true,
    page: this.pageNumber(),
    pageSize,
  }));
  protected readonly products = rxResource({
    params: () => this.query(),
    stream: ({ params }) => this.api.products(params),
  });
  protected readonly list = lastValue(this.products);
  protected readonly count = computed(() => {
    const list = this.list();
    return list && list.total > 0 ? showing(list) : '';
  });
}
