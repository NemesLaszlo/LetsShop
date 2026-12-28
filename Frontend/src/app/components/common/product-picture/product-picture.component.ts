import { booleanAttribute, Component, computed, inject, input } from '@angular/core';
import { PictureSize, pictureSizes, ProductsApiService } from '@services/api/products-api.service';

/** A picture of a product in its square, or a drawn box when there is none. The browser takes the file that is wide enough. */
@Component({
  selector: 'app-product-picture',
  templateUrl: './product-picture.component.html',
  styleUrl: './product-picture.component.scss',
})
export class ProductPictureComponent {
  private readonly productsApiService = inject(ProductsApiService);

  readonly pictureId = input.required<string | null>();
  /** Only where the name is not written next to it. */
  readonly alt = input('');
  /** How wide it is on the page, like the attribute of an image: "(min-width: 720px) 25vw, 50vw". */
  readonly sizes = input('320px');
  /** At the top of the page, where it is loaded at once and not only when somebody scrolls to it. */
  readonly first = input(false, { transform: booleanAttribute });

  protected readonly files = computed(() => {
    const id = this.pictureId();
    if (!id) return null;
    const urlOf = (size: PictureSize) => this.productsApiService.pictureUrl(id, size);
    return {
      small: urlOf(320),
      all: pictureSizes.map((size) => `${urlOf(size)} ${size}w`).join(', '),
    };
  });
}
