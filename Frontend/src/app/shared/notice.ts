import { Component, input } from '@angular/core';
import { MatIcon } from '@angular/material/icon';

/** A short text in a box, next to what it is about: an error, or something to know before going on. */
@Component({
  selector: 'app-notice',
  imports: [MatIcon],
  template: `
    @if (tone() === 'error') {
      <mat-icon svgIcon="error" />
    }
    <div><ng-content /></div>
  `,
  styles: `
    :host {
      display: flex;
      gap: 0.5rem;
      padding: 0.75rem;
      border-radius: 8px;
      background: var(--mat-sys-secondary-container);
      color: var(--mat-sys-on-secondary-container);
      font-size: 0.875rem;
      line-height: 1.25rem;
    }
    :host(.error) {
      background: var(--mat-sys-error-container);
      color: var(--mat-sys-on-error-container);
    }
    mat-icon {
      flex: none;
      width: 20px;
      height: 20px;
    }
    div {
      min-width: 0;
      overflow-wrap: anywhere;
    }
  `,
  host: { '[class.error]': 'tone() === "error"' },
})
export class Notice {
  readonly tone = input<'error' | 'info'>('info');
}
