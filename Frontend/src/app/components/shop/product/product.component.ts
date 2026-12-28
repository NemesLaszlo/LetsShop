import { Component, computed, effect, inject, input, linkedSignal, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { MatButton } from '@angular/material/button';
import { MatIcon } from '@angular/material/icon';
import { PageStatusComponent } from '@components/common/page-status/page-status.component';
import { ProductPictureComponent } from '@components/common/product-picture/product-picture.component';
import { QuantityComponent } from '@components/common/quantity/quantity.component';
import { MoneyPipe } from '@pipes/money.pipe';
import { Product, ProductsApiService } from '@services/api/products-api.service';
import { PageTitleService } from '@services/app/page-title.service';
import { BasketService } from '@services/basket/basket.service';

/** One product with its pictures, and how many of it go into the basket. */
@Component({
  selector: 'app-product',
  imports: [
    MatButton,
    MatIcon,
    MoneyPipe,
    PageStatusComponent,
    ProductPictureComponent,
    QuantityComponent,
  ],
  templateUrl: './product.component.html',
  styleUrl: './product.component.scss',
})
export class ProductComponent {
  private readonly basketService = inject(BasketService);
  private readonly pageTitleService = inject(PageTitleService);
  private readonly productsApiService = inject(ProductsApiService);

  /** From the address: /products/p1 */
  readonly id = input.required<string>();

  protected readonly productResource = rxResource({
    params: () => this.id(),
    stream: ({ params }) => this.productsApiService.get(params),
  });
  protected readonly product = computed(() =>
    this.productResource.hasValue() ? this.productResource.value() : undefined,
  );
  /** The large picture. Another product starts with its first one. */
  protected readonly shownPictureId = linkedSignal(() => this.product()?.pictureIds[0] ?? null);
  protected readonly quantity = linkedSignal(() => {
    // Read here, so that another product starts with one again.
    this.id();
    return 1;
  });
  /** A second click does nothing until the first one is answered. */
  private readonly isAdding = signal(false);

  protected readonly stockText = computed(() => {
    const product = this.product();
    if (!product) return '';
    if (product.availability === 'SoldOut') return 'Sold out';
    return product.stock === null ? 'In stock' : `Only ${product.stock} left`;
  });

  constructor() {
    effect(() => this.pageTitleService.set(this.product()?.name ?? 'Product'));
  }

  protected async addToBasket(product: Product): Promise<void> {
    if (this.isAdding()) return;
    this.isAdding.set(true);
    await this.basketService.add(product, this.quantity());
    this.isAdding.set(false);
  }
}
