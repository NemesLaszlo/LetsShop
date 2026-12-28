import { Component, computed, effect, inject, input } from '@angular/core';
import { MatButton, MatIconButton } from '@angular/material/button';
import { MatIcon } from '@angular/material/icon';
import { Router } from '@angular/router';
import { ScreenService } from '@services/screen/screen.service';

/**
 * The pages to offer: the first, the last and the current with `beside` more at each side; `null` is a gap. A phone has room
 * for five numbers, but not for five and the gaps between them.
 */
export function pagesToShow(current: number, count: number, beside: 0 | 1 = 1): (number | null)[] {
  if (count <= 5) return Array.from({ length: count }, (_, index) => index + 1);
  const from = Math.min(Math.max(current - beside, 1), count - 2 * beside);
  const middle = Array.from({ length: 2 * beside + 1 }, (_, index) => from + index);
  const pages = [...new Set([1, ...middle, count])].sort((a, b) => a - b);
  return pages.flatMap((page, index) =>
    index > 0 && page - pages[index - 1] > 1 ? [null, page] : [page],
  );
}

/**
 * Previous, page numbers and next. The number is in the address (`?page=2`), and the page with the list reads it there. It
 * shows nothing when everything fits on one page.
 */
@Component({
  selector: 'app-paginator',
  imports: [MatButton, MatIcon, MatIconButton],
  templateUrl: './paginator.component.html',
  styleUrl: './paginator.component.scss',
})
export class PaginatorComponent {
  private readonly router = inject(Router);
  private readonly screenService = inject(ScreenService);

  /** The first page is 1. */
  readonly page = input.required<number>();
  readonly pageSize = input.required<number>();
  readonly total = input.required<number>();

  protected readonly count = computed(() => Math.ceil(this.total() / this.pageSize()));
  protected readonly pages = computed(() =>
    pagesToShow(this.page(), this.count(), this.screenService.isPhone() ? 0 : 1),
  );

  constructor() {
    // An old link, or a list that got shorter. Without a step in the history, so that "back" does not come here again.
    effect(() => {
      if (this.count() > 0 && this.page() > this.count()) this.open(this.count(), true);
    });
  }

  protected go(page: number): void {
    if (page !== this.page() && page >= 1 && page <= this.count()) this.open(page, false);
  }

  private open(page: number, replaceUrl: boolean): void {
    void this.router.navigate([], {
      queryParams: { page: page === 1 ? null : page },
      queryParamsHandling: 'merge',
      replaceUrl,
    });
  }
}
