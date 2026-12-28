import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { Component, computed, inject } from '@angular/core';
import { MatButton, MatIconButton } from '@angular/material/button';
import { MatIcon } from '@angular/material/icon';
import { FilterLinksComponent } from '@components/shop/filter-links/filter-links.component';
import { sorts } from '@components/shop/shop-filter';
import { FilterSheetData } from './filter-sheet-data';

/** The filters and the order on a phone. A choice takes effect at once, and the button only closes. */
@Component({
  selector: 'app-filter-sheet',
  imports: [FilterLinksComponent, MatButton, MatIcon, MatIconButton],
  templateUrl: './filter-sheet.component.html',
  styleUrl: './filter-sheet.component.scss',
})
export class FilterSheetComponent {
  private readonly dialogRef = inject(DialogRef);
  private readonly data = inject<FilterSheetData>(DIALOG_DATA);

  protected readonly sorts = sorts;
  protected readonly query = this.data.query;
  protected readonly choices = this.data.choices;
  protected readonly showLabel = computed(() => {
    const total = this.data.total();
    if (total === undefined) return 'Show products';
    return total === 1 ? 'Show 1 product' : `Show ${total} products`;
  });

  protected close(): void {
    this.dialogRef.close();
  }
}
