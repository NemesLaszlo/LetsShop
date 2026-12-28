import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { Component, inject, Signal } from '@angular/core';
import { MatButton, MatIconButton } from '@angular/material/button';
import { MatIcon } from '@angular/material/icon';
import { ChoiceLinks } from './choice-links';
import { FilterChoices } from './filter-choices';
import { ShopQuery, sorts } from './shop-query';

/** Signals, because the sheet stays open while its choices change the list behind it. */
export interface FilterSheetData {
  query: Signal<ShopQuery>;
  choices: Signal<FilterChoices>;
  /** How many products there are now. Undefined while they are loading. */
  total: Signal<number | undefined>;
}

/** The filters and the order on a phone. A choice takes effect at once, and the button only closes. */
@Component({
  selector: 'app-filter-sheet',
  imports: [ChoiceLinks, MatButton, MatIcon, MatIconButton],
  template: `
    <div class="top">
      <strong>Filter and sort</strong>
      <button matIconButton type="button" aria-label="Close" (click)="ref.close()">
        <mat-icon svgIcon="close" />
      </button>
    </div>
    <app-choice-links pills label="Sort by" part="sort" [choices]="sorts" [chosen]="query().sort" />
    <app-choice-links
      pills
      label="Brand"
      part="brand"
      [choices]="choices().brands"
      [chosen]="query().brand"
    />
    <app-choice-links
      pills
      label="Type"
      part="type"
      [choices]="choices().types"
      [chosen]="query().type"
    />
    <div class="end">
      <button matButton="filled" type="button" aria-live="polite" (click)="ref.close()">
        @switch (total()) {
          @case (undefined) {
            Show products
          }
          @case (1) {
            Show 1 product
          }
          @default {
            Show {{ total() }} products
          }
        }
      </button>
    </div>
  `,
  styles: `
    :host {
      display: grid;
      gap: 1.25rem;
      padding: 0.375rem 1rem 0;
    }
    .top {
      display: flex;
      align-items: center;
      justify-content: space-between;
      margin: 0 -0.625rem -0.75rem 0;
    }
    // Always in view, however many brands there are.
    .end {
      position: sticky;
      bottom: 0;
      display: grid;
      margin: 0 -1rem;
      padding: 0.75rem 1rem 1rem;
      border-top: 1px solid var(--mat-sys-outline-variant);
      background: var(--mat-sys-surface);
    }
  `,
})
export class FilterSheet {
  protected readonly ref = inject(DialogRef);
  private readonly data = inject<FilterSheetData>(DIALOG_DATA);
  protected readonly query = this.data.query;
  protected readonly choices = this.data.choices;
  protected readonly total = this.data.total;
  protected readonly sorts = sorts;
}
