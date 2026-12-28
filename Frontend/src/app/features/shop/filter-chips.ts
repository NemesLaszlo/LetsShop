import { Component, computed, input, output } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { MatIcon } from '@angular/material/icon';
import { FilterChoices } from './filter-choices';
import { changeOf, ShopQuery, withoutFilters } from './shop-query';

/** What is chosen, each with a cross to take it away, and "Reset" for all of it. */
@Component({
  selector: 'app-filter-chips',
  imports: [MatButton, MatIcon],
  template: `
    @for (chip of chips(); track chip.part) {
      <button
        class="chip"
        type="button"
        [attr.aria-label]="'Remove ' + chip.label"
        (click)="removed.emit(chip.without)"
      >
        <span>{{ chip.label }}</span>
        <mat-icon svgIcon="close" />
      </button>
    }
    <button matButton type="button" (click)="removed.emit(withoutFilters)">Reset</button>
  `,
  styles: `
    :host {
      display: flex;
      flex-wrap: wrap;
      gap: 0.5rem;
      min-width: 0;
    }
    .chip {
      display: flex;
      align-items: center;
      gap: 0.5rem;
      min-width: 0;
      min-height: 44px;
      padding: 0.25rem 0.625rem 0.25rem 0.875rem;
      border: 1px solid var(--mat-sys-outline-variant);
      border-radius: 8px;
      background: var(--mat-sys-surface);
      color: var(--mat-sys-on-surface);
      font: inherit;
      font-size: 0.9375rem;
      text-align: left;
      cursor: pointer;

      &:hover {
        background: var(--mat-sys-surface-variant);
      }
    }
    span {
      min-width: 0;
      overflow-wrap: anywhere;
    }
    mat-icon {
      flex: none;
      width: 18px;
      height: 18px;
      color: var(--mat-sys-on-surface-variant);
    }
  `,
})
export class FilterChips {
  readonly query = input.required<ShopQuery>();
  readonly choices = input.required<FilterChoices>();
  /** The change for the address. */
  readonly removed = output<Record<string, string | null>>();

  protected readonly withoutFilters = withoutFilters;
  protected readonly chips = computed(() => {
    const { search, brand, type } = this.query();
    const { brands, types } = this.choices();
    return [
      { part: 'search', label: search && `“${search}”` },
      { part: 'brand', label: brand && brands.find(({ value }) => value === brand)?.label },
      { part: 'type', label: type && types.find(({ value }) => value === type)?.label },
    ]
      .filter(({ label }) => !!label)
      .map((chip) => ({ ...chip, without: changeOf({ [chip.part]: '' }) }));
  });
}
