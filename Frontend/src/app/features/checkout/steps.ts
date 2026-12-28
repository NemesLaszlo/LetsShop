import { Component, computed, inject, input } from '@angular/core';
import { MatIcon } from '@angular/material/icon';
import { RouterLink } from '@angular/router';
import { links } from '@constants/links';
import { ScreenService } from '@services/screen/screen.service';

/** What is asked before the order. The payment comes after it and has an address of its own. */
export const steps = ['address', 'delivery', 'review'] as const;
export type Step = (typeof steps)[number];

export const stepNames = {
  address: 'Address',
  delivery: 'Delivery',
  review: 'Review',
  payment: 'Payment',
} as const;

/** Where somebody is in the checkout. On a phone it is one line above the heading: "Step 2 of 4". */
@Component({
  selector: 'app-checkout-steps',
  imports: [MatIcon, RouterLink],
  template: `
    @if (screen.isPhone()) {
      <p class="muted small">Step {{ position() + 1 }} of {{ all.length }}</p>
    } @else {
      <ol role="list" aria-label="Steps of the checkout">
        @for (step of all; track step.key) {
          <li
            [class.done]="$index < position()"
            [attr.aria-current]="$index === position() ? 'step' : null"
          >
            <span class="mark" aria-hidden="true">
              @if ($index < position()) {
                <mat-icon svgIcon="done" />
              } @else {
                {{ $index + 1 }}
              }
            </span>
            @if (canOpen($index)) {
              <a [routerLink]="links.checkoutStep(step.key)">{{ step.name }}</a>
            } @else {
              <span>{{ step.name }}</span>
            }
          </li>
        }
      </ol>
    }
  `,
  styles: `
    ol {
      display: flex;
      margin-bottom: 1.5rem;
    }
    li {
      display: flex;
      align-items: center;
      gap: 0.5rem;
      min-height: 44px;
      color: var(--mat-sys-on-surface-variant);
    }
    // The line to the next step
    li + li::before {
      content: '';
      width: clamp(1rem, 4vw, 3.5rem);
      height: 1px;
      margin: 0 0.5rem;
      background: var(--mat-sys-outline-variant);
    }
    li[aria-current] {
      color: var(--mat-sys-on-surface);
      font-weight: 600;
    }
    .mark {
      display: grid;
      place-items: center;
      width: 26px;
      height: 26px;
      border: 1px solid var(--mat-sys-outline);
      border-radius: 50%;
      font-size: 0.8125rem;
      line-height: 1;
    }
    [aria-current] .mark {
      border-color: var(--app-action);
      background: var(--app-action);
      color: var(--app-on-action);
    }
    .done .mark {
      border-color: var(--mat-sys-outline-variant);
    }
    mat-icon {
      width: 16px;
      height: 16px;
    }
    a {
      display: flex;
      align-items: center;
      min-height: 44px;
      color: inherit;
      text-decoration: none;

      &:hover {
        text-decoration: underline;
      }
    }
  `,
})
export class CheckoutSteps {
  protected readonly screen = inject(ScreenService);
  protected readonly links = links;
  protected readonly all = Object.entries(stepNames).map(([key, name]) => ({ key, name }));

  readonly current = input.required<keyof typeof stepNames>();
  /** The last step that can be opened. Without it none can, because the order is placed. */
  readonly open = input<Step>();
  protected readonly position = computed(() =>
    this.all.findIndex(({ key }) => key === this.current()),
  );

  protected canOpen(index: number): boolean {
    const open = this.open();
    return open !== undefined && index !== this.position() && index <= steps.indexOf(open);
  }
}
