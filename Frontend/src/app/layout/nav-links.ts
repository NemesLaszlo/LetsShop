import { booleanAttribute, Component, input } from '@angular/core';
import { MatIcon } from '@angular/material/icon';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { NavigationEntry, pageOrBelow, samePage } from './navigation';

/** The list of links in the drawer and at the side of the administration. */
@Component({
  selector: 'app-nav-links',
  imports: [MatIcon, RouterLink, RouterLinkActive],
  template: `
    <ul role="list">
      @for (entry of entries(); track entry.link) {
        <li>
          <a
            [routerLink]="entry.link"
            routerLinkActive="active"
            ariaCurrentWhenActive="page"
            [routerLinkActiveOptions]="entry.exact ? samePage : pageOrBelow"
          >
            <mat-icon [svgIcon]="entry.icon" />
            <span [class.visually-hidden]="rail()">{{ entry.label }}</span>
          </a>
        </li>
      }
    </ul>
  `,
  styles: `
    a {
      position: relative;
      display: flex;
      align-items: center;
      gap: 0.75rem;
      min-height: 44px;
      padding: 0.25rem 0.75rem;
      border-radius: 8px;
      color: var(--mat-sys-on-surface);
      text-decoration: none;

      &:hover {
        background: var(--mat-sys-surface-variant);
      }
      &.active {
        background: var(--mat-sys-surface-variant);
        font-weight: 600;
      }
      &.active::before {
        content: '';
        position: absolute;
        inset: 0.625rem auto 0.625rem 0;
        width: 3px;
        border-radius: 2px;
        background: var(--app-brand);
      }
    }
    mat-icon {
      flex: none;
      width: 22px;
      height: 22px;
      color: var(--mat-sys-on-surface-variant);
    }
  `,
})
export class NavLinks {
  readonly entries = input.required<readonly NavigationEntry[]>();
  /** Only the icons. The names are still there for a screen reader. */
  readonly rail = input(false, { transform: booleanAttribute });
  protected readonly samePage = samePage;
  protected readonly pageOrBelow = pageOrBelow;
}
