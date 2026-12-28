import { Component, computed, inject } from '@angular/core';
import { MatIcon } from '@angular/material/icon';
import { RouterLink } from '@angular/router';
import { PageTitleService } from '@services/app/page-title.service';
import { CurrentPage } from '../core/current-page';

/**
 * The way back up: "Orders / Order 100027". The pages above come from the route (`data: { parents: [...] }`), the last part
 * is the title of the page. A page without parents has none. On a phone it is one link to the page above. The frame shows
 * them, so a page does nothing for it.
 */
@Component({
  selector: 'app-breadcrumbs',
  imports: [MatIcon, RouterLink],
  template: `
    @if (parents().length > 0) {
      <nav aria-label="Breadcrumbs">
        <ol role="list" class="small">
          @for (parent of parents(); track parent.link) {
            <li>
              <a [routerLink]="parent.link"><mat-icon svgIcon="previous" />{{ parent.label }}</a>
            </li>
          }
          <li class="here muted" aria-current="page">{{ title() }}</li>
        </ol>
      </nav>
    }
  `,
  styles: `
    ol {
      display: flex;
      align-items: center;
      min-height: 44px;
      margin: -0.75rem 0 0.25rem;
    }
    li {
      display: none;
    }
    // The last page above, as "‹ Orders"
    li:nth-last-child(2) {
      display: block;
    }
    a {
      display: flex;
      align-items: center;
      min-width: 44px;
      min-height: 44px;
      color: var(--mat-sys-on-surface);
      text-decoration: none;

      &:hover {
        text-decoration: underline;
      }
    }
    mat-icon {
      width: 20px;
      height: 20px;
      margin-left: -5px;
    }
    @media (min-width: 720px) {
      li,
      li:nth-last-child(2) {
        display: flex;
        align-items: center;
      }
      a {
        position: relative;
        min-width: 0;
      }
      // A short word such as "Shop" is too narrow for a finger, so the space beside it belongs to it.
      a::after {
        content: '';
        position: absolute;
        inset: 0 -0.5rem;
      }
      mat-icon {
        display: none;
      }
      li + li::before {
        content: '/' / '';
        margin: 0 0.625rem;
        color: var(--mat-sys-outline);
      }
      .here {
        overflow-wrap: anywhere;
      }
    }
  `,
})
export class Breadcrumbs {
  private readonly page = inject(CurrentPage);
  protected readonly title = inject(PageTitleService).current;
  protected readonly parents = computed(() => this.page.data().parents ?? []);
}
