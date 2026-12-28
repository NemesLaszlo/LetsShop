import { Component, computed, effect, inject, input, linkedSignal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { MatButton } from '@angular/material/button';
import { MatIcon } from '@angular/material/icon';
import { CatalogApi } from '../../api/catalog-api';
import { PageTitle } from '../../core/page-title';
import { MoneyPipe } from '../../shared/money-pipe';
import { AddToBasket } from '../../shared/product/add-to-basket';
import { ProductPicture } from '../../shared/product/product-picture';
import { Quantity } from '../../shared/product/quantity';
import { LoadState } from '../../shared/states/load-state';

@Component({
  selector: 'app-product-page',
  imports: [LoadState, MatButton, MatIcon, MoneyPipe, ProductPicture, Quantity],
  templateUrl: './product-page.html',
  styleUrl: './product-page.scss',
})
export class ProductPage {
  private readonly api = inject(CatalogApi);
  protected readonly basket = inject(AddToBasket);
  readonly id = input.required<string>();

  protected readonly product = rxResource({
    params: () => this.id(),
    stream: ({ params }) => this.api.product(params),
  });
  private readonly pictures = computed(() =>
    this.product.hasValue() ? this.product.value().pictureIds : [],
  );
  /** The large picture. Another product starts with its first one. */
  protected readonly shown = linkedSignal(() => this.pictures()[0] ?? null);
  protected readonly quantity = linkedSignal({ source: this.id, computation: () => 1 });
  protected readonly stockText = computed(() => {
    if (!this.product.hasValue()) return '';
    const { availability, stock } = this.product.value();
    if (availability === 'SoldOut') return 'Sold out';
    return stock === null ? 'In stock' : `Only ${stock} left`;
  });

  constructor() {
    const title = inject(PageTitle);
    effect(() => title.set(this.product.hasValue() ? this.product.value().name : 'Product'));
  }
}
