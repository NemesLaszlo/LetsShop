import { Component, effect, inject, signal } from '@angular/core';
import { form, FormField, FormRoot, required } from '@angular/forms/signals';
import { MatButton } from '@angular/material/button';
import { MatRadioButton, MatRadioGroup } from '@angular/material/radio';
import { Router, RouterLink } from '@angular/router';
import { EmptyStateComponent } from '@components/common/empty-state/empty-state.component';
import { links } from '@constants/links';
import { MoneyPipe } from '@pipes/money.pipe';
import { submission } from '../../shared/form/submission';
import { SubmitButton } from '../../shared/submit-button';
import { Checkout } from './checkout';

@Component({
  selector: 'app-delivery-step',
  imports: [
    FormField,
    FormRoot,
    MatButton,
    MatRadioButton,
    MatRadioGroup,
    MoneyPipe,
    RouterLink,
    EmptyStateComponent,
    SubmitButton,
  ],
  template: `
    @if (checkout.methods().length === 0) {
      <app-empty-state
        icon="error"
        heading="The shop cannot deliver yet"
        text="It has no way to deliver at the moment. Your basket stays as it is."
      />
    } @else {
      <form class="stack" [formRoot]="form">
        <mat-radio-group
          class="panel choices"
          aria-label="Delivery"
          [attr.aria-describedby]="problem() ? 'delivery-problem' : null"
          [formField]="form.id"
        >
          @for (method of checkout.methods(); track method.id) {
            <mat-radio-button class="choice-row" [value]="method.id">
              <span class="method">
                <strong>{{ method.name }}</strong>
                <span class="price">
                  {{ method.price === 0 ? 'Free' : (method.price | money) }}
                </span>
                <span class="small">{{ method.deliveryTime }}</span>
                @if (method.description) {
                  <span class="small muted">{{ method.description }}</span>
                }
              </span>
            </mat-radio-button>
          }
        </mat-radio-group>
        <p id="delivery-problem" class="problem small" role="alert" [hidden]="!problem()">
          {{ problem() }}
        </p>
        <div class="actions">
          <app-submit-button [busy]="form().submitting()">Continue to review</app-submit-button>
          <a matButton [routerLink]="links.checkoutStep('address')">Back</a>
        </div>
      </form>
    }
  `,
  styles: `
    .method {
      display: grid;
      grid-template-columns: minmax(0, 1fr) auto;
      gap: 0.125rem 1rem;
      overflow-wrap: anywhere;
    }
    .price {
      font-variant-numeric: tabular-nums;
    }
    .small {
      grid-column: 1 / -1;
    }
  `,
  styleUrl: './choices.scss',
})
export class DeliveryStep {
  protected readonly checkout = inject(Checkout);
  private readonly router = inject(Router);
  protected readonly links = links;

  private readonly model = signal({ id: this.start() });
  protected readonly form = form(
    this.model,
    (path) => required(path.id, { message: 'Choose how the order should arrive.' }),
    {
      submission: submission(() => this.router.navigateByUrl(links.checkoutStep('review'))),
    },
  );

  constructor() {
    // The total beside it follows the choice at once.
    effect(() => {
      const { id } = this.model();
      if (id) this.checkout.setDeliveryMethod(id);
    });
  }

  protected problem(): string | undefined {
    const field = this.form.id();
    return field.touched() ? field.errors()[0]?.message : undefined;
  }

  /** What was chosen before. Nobody chooses for the customer, unless there is only one. */
  private start(): string {
    const methods = this.checkout.methods();
    return this.checkout.method()?.id ?? (methods.length === 1 ? methods[0].id : '');
  }
}
