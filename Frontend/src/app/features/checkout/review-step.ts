import { Component, inject, signal } from '@angular/core';
import { form, FormRoot } from '@angular/forms/signals';
import { MatButton } from '@angular/material/button';
import { RouterLink } from '@angular/router';
import { links } from '@constants/links';
import { MoneyPipe } from '@pipes/money.pipe';
import { ScreenService } from '@services/screen/screen.service';
import { AppInfo } from '../../core/app-info';
import { AddressText } from '../../shared/address/address-text';
import { FormError } from '../../shared/form/form-error';
import { submission } from '../../shared/form/submission';
import { OrderSummary } from '../../shared/order/order-summary';
import { SubmitButton } from '../../shared/submit-button';
import { Checkout } from './checkout';

/** Everything once more, and the button that orders. */
@Component({
  selector: 'app-review-step',
  imports: [
    AddressText,
    FormError,
    FormRoot,
    MatButton,
    MoneyPipe,
    OrderSummary,
    RouterLink,
    SubmitButton,
  ],
  template: `
    <dl class="panel">
      <div>
        <dt class="small muted">Email</dt>
        <dd>
          <div>{{ checkout.email() }}</div>
          <a matButton aria-label="Change the email" [routerLink]="links.checkoutStep('address')"
            >Change</a
          >
        </dd>
      </div>
      <div>
        <dt class="small muted">Address</dt>
        <dd>
          <div>
            @if (checkout.address(); as address) {
              <app-address [address]="address" />
            }
          </div>
          <a matButton aria-label="Change the address" [routerLink]="links.checkoutStep('address')"
            >Change</a
          >
        </dd>
      </div>
      @if (checkout.method(); as method) {
        <div>
          <dt class="small muted">Delivery</dt>
          <dd>
            <div>
              {{ method.name }}, {{ method.price === 0 ? 'free' : (method.price | money) }}
              <span class="small muted">{{ method.deliveryTime }}</span>
            </div>
            <a
              matButton
              aria-label="Change the delivery"
              [routerLink]="links.checkoutStep('delivery')"
              >Change</a
            >
          </dd>
        </div>
      }
    </dl>
    @if (!screen.isWide() && checkout.content(); as content) {
      <section class="panel" aria-label="Summary">
        <app-order-summary
          [items]="content.items"
          [subtotal]="content.subtotal"
          [delivery]="checkout.method()?.price ?? null"
        />
      </section>
    }
    <form class="stack" [formRoot]="form">
      @if (shop.terms || shop.returns) {
        <p class="small">
          Before you order, please read
          @if (shop.terms) {
            <a [href]="shop.terms" target="_blank" rel="noopener">the terms of the shop</a>
          }
          @if (shop.terms && shop.returns) {
            and
          }
          @if (shop.returns) {
            <a [href]="shop.returns" target="_blank" rel="noopener">how returns work</a
            ><span>.</span>
          }
        </p>
      }
      <app-form-error [form]="form" />
      <div class="actions">
        <app-submit-button [busy]="form().submitting()">Place order and pay</app-submit-button>
        <a matButton [routerLink]="links.checkoutStep('delivery')">Back</a>
      </div>
    </form>
  `,
  styles: `
    :host {
      display: grid;
      grid-template-columns: minmax(0, 1fr);
      align-content: start;
      gap: 1.25rem;
    }
    section {
      padding: 1rem;
    }
    dl > div {
      padding: 0.875rem 0.25rem 0.875rem 1rem;
    }
    dl > div + div {
      border-top: 1px solid var(--mat-sys-outline-variant);
    }
    dd {
      display: grid;
      grid-template-columns: minmax(0, 1fr) auto;
      align-items: start;
    }
    // As high as a finger needs, without making the row of one line higher
    dd a {
      margin-block: -0.75rem -0.625rem;
    }
    dd div {
      overflow-wrap: anywhere;
    }
    dd span {
      display: block;
    }
    @media (max-width: 719.98px) {
      .actions {
        display: grid;
      }
    }
  `,
})
export class ReviewStep {
  protected readonly checkout = inject(Checkout);
  protected readonly screen = inject(ScreenService);
  protected readonly links = links;
  protected readonly shop = inject(AppInfo).shop().links;
  protected readonly form = form(signal({}), {
    submission: submission(() => this.checkout.placeOrder()),
  });
}
