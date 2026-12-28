import { BreakpointObserver } from '@angular/cdk/layout';
import { computed, inject, Injectable } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';

/** The first width of each size. The same numbers are in the media queries of the style sheets. */
const from = { tablet: 720, turned: 1000, desktop: 1280 };

export type ScreenSize = 'phone' | keyof typeof from;

/**
 * How wide the page is, for a layout that a style sheet alone cannot change, such as filters that are a column here and a
 * sheet there. Where it can, use a media query.
 */
@Injectable({ providedIn: 'root' })
export class ScreenService {
  private readonly queries = Object.entries(from).map(
    ([size, width]) => [size as ScreenSize, `(min-width: ${width}px)`] as const,
  );
  private readonly matches = toSignal(
    inject(BreakpointObserver).observe(this.queries.map(([, query]) => query)),
    { requireSync: true },
  );

  readonly size = computed<ScreenSize>(
    () =>
      this.queries.filter(([, query]) => this.matches().breakpoints[query]).at(-1)?.[0] ?? 'phone',
  );
  readonly isPhone = computed(() => this.size() === 'phone');
  /** Wide enough for something next to the page: a tablet turned sideways, or a desktop. */
  readonly isWide = computed(() => this.size() === 'turned' || this.size() === 'desktop');
}
