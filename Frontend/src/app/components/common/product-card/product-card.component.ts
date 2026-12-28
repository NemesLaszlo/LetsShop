import { booleanAttribute, Component, computed, inject, input, signal } from '@angular/core';
import { MatIconButton } from '@angular/material/button';
import { MatIcon } from '@angular/material/icon';
import { RouterLink } from '@angular/router';
import { ProductPictureComponent } from '@components/common/product-picture/product-picture.component';
import { links } from '@constants/links';
import { MoneyPipe } from '@pipes/money.pipe';
import { ProductSummary } from '@services/api/products-api.service';
import { BasketService } from '@services/basket/basket.service';

/** A product in a list: picture, brand, name, price, and a button that puts one into the basket. */
@Component({
  selector: 'app-product-card',
  imports: [MatIcon, MatIconButton, MoneyPipe, ProductPictureComponent, RouterLink],
  templateUrl: './product-card.component.html',
  styleUrl: './product-card.component.scss',
})
export class ProductCardComponent {
  private readonly basketService = inject(BasketService);

  readonly product = input.required<ProductSummary>();
  /** Its picture is loaded at once, see `ProductPictureComponent`. */
  readonly first = input(false, { transform: booleanAttribute });

  /** A second click does nothing until the first one is answered. */
  private readonly isAdding = signal(false);
  protected readonly link = computed(() => links.product(this.product().id));
  protected readonly isSoldOut = computed(() => this.product().availability === 'SoldOut');

  protected async addToBasket(): Promise<void> {
    if (this.isAdding()) return;
    this.isAdding.set(true);
    await this.basketService.add(this.product());
    this.isAdding.set(false);
  }
}
