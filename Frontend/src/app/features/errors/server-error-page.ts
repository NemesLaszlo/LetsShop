import { Component, computed, DOCUMENT, inject, input, signal } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { EmptyStateComponent } from '@components/common/empty-state/empty-state.component';
import { Connection } from '../../core/connection';
import { safeReturnUrl } from '../../core/return-url';

/**
 * Shown when the application cannot start, because the server does not answer, or when the files of a page cannot be loaded.
 * It has no frame: name, currency and basket are what the server did not say.
 */
@Component({
  selector: 'app-server-error-page',
  imports: [MatButton, EmptyStateComponent],
  template: `
    <main id="main" tabindex="-1">
      <h1 class="visually-hidden">Something went wrong</h1>
      <app-empty-state
        [icon]="connection.online() ? 'error' : 'offline'"
        [heading]="heading()"
        [text]="text()"
      >
        <button matButton="outlined" type="button" [disabled]="trying()" (click)="retry()">
          Try again
        </button>
      </app-empty-state>
    </main>
  `,
  styles: `
    main {
      display: grid;
      align-content: center;
      min-height: 100dvh;
    }
  `,
})
export class ServerErrorPage {
  private readonly document = inject(DOCUMENT);
  protected readonly connection = inject(Connection);
  readonly returnUrl = input<string>();
  protected readonly trying = signal(false);

  protected readonly heading = computed(() =>
    this.connection.online() ? 'The server does not answer' : 'You are offline',
  );
  protected readonly text = computed(() =>
    this.connection.online()
      ? 'Try again in a few minutes.'
      : 'Check your connection and try again.',
  );

  /** Loads the whole application again, because its files may be what is missing. Without a server, this page stays. */
  protected async retry(): Promise<void> {
    this.trying.set(true);
    try {
      await fetch(this.document.baseURI, { method: 'HEAD', cache: 'no-store' });
      this.document.location.assign(safeReturnUrl(this.returnUrl()));
    } catch {
      this.trying.set(false);
    }
  }
}
