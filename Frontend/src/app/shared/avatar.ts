import { Component, computed, input } from '@angular/core';

/** The first letter of a name in a circle, next to the name itself. */
@Component({
  selector: 'app-avatar',
  template: '',
  styles: `
    :host {
      display: inline-grid;
      place-items: center;
      flex: none;
      width: 32px;
      height: 32px;
      border-radius: 50%;
      background: var(--mat-sys-surface-variant);
      color: var(--mat-sys-on-surface-variant);
      font-size: 0.875rem;
      line-height: 1;
      font-weight: 600;
    }
    // Drawn here, because the letter is a picture and not a part of the name of a button around it.
    :host::before {
      content: attr(data-letter);
    }
  `,
  host: { 'aria-hidden': 'true', '[attr.data-letter]': 'letter()' },
})
export class Avatar {
  readonly name = input.required<string>();
  protected readonly letter = computed(() => this.name().trim().charAt(0).toUpperCase());
}
