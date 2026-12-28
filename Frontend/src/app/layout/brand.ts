import { Component, inject } from '@angular/core';
import { AppInfo } from '../core/app-info';

/** The picture and the name of the shop. */
@Component({
  selector: 'app-brand',
  template: `
    <img [src]="info.logo()" alt="" />
    <span>{{ info.name() }}</span>
  `,
  styles: `
    :host {
      display: inline-flex;
      align-items: center;
      gap: 0.625rem;
      min-width: 0;
      font-size: 1.0625rem;
      font-weight: 650;
      letter-spacing: -0.01em;
      color: var(--mat-sys-on-surface);
    }
    // A logo of the seller may be wide.
    img {
      flex: none;
      height: 28px;
      max-width: 7rem;
      object-fit: contain;
    }
    span {
      overflow: hidden;
      text-overflow: ellipsis;
      white-space: nowrap;
    }
  `,
})
export class Brand {
  protected readonly info = inject(AppInfo);
}
