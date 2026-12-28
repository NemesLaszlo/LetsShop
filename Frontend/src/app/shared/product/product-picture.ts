import { booleanAttribute, Component, computed, inject, input } from '@angular/core';
import { CatalogApi, pictureSizes } from '../../api/catalog-api';

/** A picture of a product in its square, or a drawn box when there is none. The browser takes the file that is wide enough. */
@Component({
  selector: 'app-product-picture',
  template: `
    @if (files(); as file) {
      <img
        [attr.sizes]="sizes()"
        [attr.srcset]="file.all"
        [src]="file.small"
        [alt]="alt()"
        [attr.loading]="first() ? null : 'lazy'"
        decoding="async"
      />
    } @else {
      <svg viewBox="0 0 64 64" aria-hidden="true">
        <path d="M12 22l20-9 20 9v21l-20 9-20-9zM12 22l20 9 20-9M32 31v21M22 17.5l20 9v7" />
      </svg>
    }
  `,
  styles: `
    :host {
      position: relative;
      display: grid;
      place-items: center;
      overflow: hidden;
      aspect-ratio: 1;
      border-radius: var(--app-tile-corner, 12px);
      background: var(--app-tile);
    }
    img {
      width: 100%;
      height: 100%;
      object-fit: contain;
    }
    svg {
      width: 36%;
      max-width: 96px;
      fill: none;
      stroke: var(--app-on-tile);
      stroke-width: 2;
      stroke-linejoin: round;
    }
    // Pictures bring a light background. In the dark theme it would be the brightest thing on the page.
    :host::after {
      content: '';
      position: absolute;
      inset: 0;
      background: var(--app-tile-shade);
      pointer-events: none;
    }
  `,
})
export class ProductPicture {
  private readonly catalog = inject(CatalogApi);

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
    const urls = pictureSizes.map((size) => [this.catalog.pictureUrl(id, size), size] as const);
    return { small: urls[0][0], all: urls.map(([url, size]) => `${url} ${size}w`).join(', ') };
  });
}
