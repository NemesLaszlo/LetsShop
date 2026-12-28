import { booleanAttribute, Component, computed, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { links } from '../../core/links';
import { Choice } from '../../shared/form/select-field';
import { changeOf } from './shop-query';

/**
 * A filter or the order of the list as links, one below the other, or as `pills` next to each other. Each leads to the list
 * with this choice and keeps what else is chosen.
 */
@Component({
  selector: 'app-choice-links',
  imports: [RouterLink],
  template: `
    <h2 [id]="id()">{{ label() }}</h2>
    <ul role="list" [attr.aria-labelledby]="id()">
      @for (choice of shown(); track choice.value) {
        <li>
          <a
            [routerLink]="links.shop"
            [queryParams]="choice.change"
            queryParamsHandling="merge"
            [attr.aria-current]="choice.value === chosen() || null"
          >
            {{ choice.label }}
          </a>
        </li>
      }
    </ul>
  `,
  styles: `
    h2 {
      margin-bottom: 0.25rem;
      font-size: 0.875rem;
      line-height: 1.25rem;
    }
    a {
      position: relative;
      display: flex;
      align-items: center;
      min-width: 44px;
      min-height: 44px;
      padding: 0.25rem 0.75rem;
      border-radius: 8px;
      color: var(--mat-sys-on-surface);
      text-decoration: none;
      overflow-wrap: anywhere;

      &:hover {
        background: var(--mat-sys-surface-variant);
      }
      &[aria-current] {
        background: var(--mat-sys-surface-variant);
        font-weight: 600;
      }
    }
    :host(:not(.pills)) {
      // The words begin where the heading begins.
      ul {
        margin: 0 -0.75rem;
      }
      a[aria-current]::before {
        content: '';
        position: absolute;
        inset: 0.625rem auto 0.625rem 0;
        width: 3px;
        border-radius: 2px;
        background: var(--app-brand);
      }
    }
    :host(.pills) {
      h2 {
        margin-bottom: 0.5rem;
      }
      ul {
        display: flex;
        flex-wrap: wrap;
        gap: 0.5rem;
      }
      a {
        justify-content: center;
        border: 1px solid var(--mat-sys-outline-variant);

        &[aria-current] {
          border-color: var(--mat-sys-on-surface);
        }
      }
    }
  `,
  host: { '[class.pills]': 'pills()' },
})
export class ChoiceLinks {
  readonly label = input.required<string>();
  /** Which part of the query it changes. */
  readonly part = input.required<'brand' | 'type' | 'sort'>();
  readonly choices = input.required<readonly Choice<string>[]>();
  readonly chosen = input.required<string>();
  readonly pills = input(false, { transform: booleanAttribute });

  protected readonly links = links;
  protected readonly id = computed(() => `choose-${this.part()}`);
  protected readonly shown = computed(() =>
    this.choices().map((choice) => ({
      ...choice,
      change: changeOf({ [this.part()]: choice.value }),
    })),
  );
}
