import { BreakpointObserver } from '@angular/cdk/layout';
import { computed, DOCUMENT, inject, Injectable, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';

export type ThemeChoice = 'system' | 'light' | 'dark';
const key = 'letsshop.theme';

/** Light or dark: as the system says, or as chosen here. The colors are in src/app/scss/colors.scss. */
@Injectable({ providedIn: 'root' })
export class Theme {
  private readonly document = inject(DOCUMENT);
  private readonly current = signal<ThemeChoice>(this.read());
  readonly choice = this.current.asReadonly();
  private readonly system = toSignal(
    inject(BreakpointObserver).observe('(prefers-color-scheme: dark)'),
    { requireSync: true },
  );
  /** For something that the style sheets do not reach, such as the payment form of Stripe. */
  readonly isDark = computed(() =>
    this.current() === 'system' ? this.system().matches : this.current() === 'dark',
  );

  constructor() {
    this.apply(this.current());
  }

  choose(choice: ThemeChoice): void {
    this.current.set(choice);
    this.apply(choice);
    try {
      localStorage.setItem(key, choice);
    } catch {
      // A browser that stores nothing still changes the theme until the page is closed.
    }
  }

  private apply(choice: ThemeChoice): void {
    const root = this.document.documentElement;
    if (choice === 'system') delete root.dataset['theme'];
    else root.dataset['theme'] = choice;
  }

  private read(): ThemeChoice {
    try {
      const value = localStorage.getItem(key);
      return value === 'light' || value === 'dark' ? value : 'system';
    } catch {
      return 'system';
    }
  }
}
