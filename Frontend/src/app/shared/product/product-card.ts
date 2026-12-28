import { booleanAttribute, Component, computed, inject, input } from '@angular/core';
import { MatIconButton } from '@angular/material/button';
import { MatIcon } from '@angular/material/icon';
import { RouterLink } from '@angular/router';
import { ProductSummary } from '../../api/catalog-api';
import { links } from '../../core/links';
import { MoneyPipe } from '../money-pipe';
import { AddToBasket } from './add-to-basket';
import { ProductPicture } from './product-picture';

/** A product in a list: picture, brand, name, price, and a button that puts one into the basket. */
@Component({
  selector: 'app-product-card',
  imports: [MatIcon, MatIconButton, MoneyPipe, ProductPicture, RouterLink],
  template: `
    <app-product-picture
      sizes="(min-width: 1280px) 280px, (min-width: 720px) 33vw, 50vw"
      [class.gone]="isSoldOut()"
      [pictureId]="product().pictureId"
      [first]="first()"
    />
    <p class="brand small muted">{{ product().brand }}</p>
    <h2>
      <a [routerLink]="link()">{{ product().name }}</a>
    </h2>
    <p class="price">{{ product().price | money }}</p>
    @if (isSoldOut()) {
      <p class="stock small muted">Sold out</p>
    } @else {
      @if (product().availability === 'LowStock') {
        <p class="stock small">Only a few left</p>
      }
      <button
        matIconButton
        type="button"
        [attr.aria-label]="'Add ' + product().name + ' to basket'"
        (click)="basket.run(product())"
      >
        <mat-icon svgIcon="add-to-basket" />
      </button>
    }
  `,
  styles: `
    :host {
      position: relative;
      display: grid;
      grid-template-columns: minmax(0, 1fr) auto;
      grid-template-rows: repeat(4, auto) 1fr;
      align-items: start;
    }
    app-product-picture,
    .brand,
    h2 {
      grid-column: 1 / -1;
    }
    .gone {
      opacity: 0.55;
    }
    .brand {
      margin-top: 0.75rem;
    }
    h2 {
      font-size: 1rem;
      line-height: 1.375rem;
    }
    a {
      color: inherit;
      text-decoration: none;
      overflow-wrap: anywhere;
    }
    // The whole card leads to the product, except the button, which lies above.
    a::after {
      content: '';
      position: absolute;
      inset: 0;
      border-radius: 12px;
    }
    a:focus-visible {
      outline: none;
    }
    a:focus-visible::after {
      outline: 2px solid var(--mat-sys-on-surface);
      outline-offset: 2px;
    }
    :host(:hover) a {
      text-decoration: underline;
      text-decoration-thickness: 1px;
    }
    .price {
      grid-area: 4 / 1;
      margin-top: 0.5rem;
      font-variant-numeric: tabular-nums;
    }
    .stock {
      grid-area: 5 / 1;
    }
    p.stock:not(.muted) {
      color: var(--mat-sys-primary);
    }
    button {
      z-index: 1;
      grid-area: 4 / 2 / span 2;
      margin: 0;
      border: 1px solid var(--mat-sys-outline-variant);
      background: var(--mat-sys-surface);
      color: var(--mat-sys-on-surface);
    }
  `,
})
export class ProductCard {
  protected readonly basket = inject(AddToBasket);
  readonly product = input.required<ProductSummary>();
  /** Its picture is loaded at once, see `ProductPicture`. */
  readonly first = input(false, { transform: booleanAttribute });
  protected readonly link = computed(() => links.product(this.product().id));
  protected readonly isSoldOut = computed(() => this.product().availability === 'SoldOut');
}
