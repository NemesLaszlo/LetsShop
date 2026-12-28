import { Component, computed, inject } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { MatIcon } from '@angular/material/icon';
import { MatMenu, MatMenuItem, MatMenuTrigger } from '@angular/material/menu';
import { AppInfo } from '../core/app-info';
import { Theme, ThemeChoice } from '../core/theme';
import { ChoiceItem } from '../shared/choice';

const themes: { value: ThemeChoice; label: string }[] = [
  { value: 'system', label: 'As the system' },
  { value: 'light', label: 'Light' },
  { value: 'dark', label: 'Dark' },
];

/** The links that the seller has set, and the choice between light and dark. */
@Component({
  selector: 'app-footer',
  imports: [ChoiceItem, MatButton, MatIcon, MatMenu, MatMenuItem, MatMenuTrigger],
  template: `
    <footer>
      <div class="inside">
        @if (links().length > 0) {
          <ul role="list">
            @for (link of links(); track link.label) {
              <li>
                <a class="small" [href]="link.address">{{ link.label }}</a>
              </li>
            }
          </ul>
        }
        <button matButton class="colors" type="button" [matMenuTriggerFor]="menu">
          Colors: {{ chosen() }}
          <mat-icon iconPositionEnd svgIcon="open" />
        </button>
        <mat-menu #menu="matMenu">
          @for (choice of themes; track choice.value) {
            <button
              mat-menu-item
              type="button"
              appChoice
              [chosen]="theme.choice() === choice.value"
              (click)="theme.choose(choice.value)"
            >
              {{ choice.label }}
            </button>
          }
        </mat-menu>
      </div>
    </footer>
  `,
  styles: `
    footer {
      border-top: 1px solid var(--mat-sys-outline-variant);
      color: var(--mat-sys-on-surface-variant);
    }
    .inside {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      justify-content: space-between;
      gap: 0.25rem 1.5rem;
      max-width: var(--app-page);
      margin: 0 auto;
      padding: 0.75rem 1rem calc(0.75rem + env(safe-area-inset-bottom));
    }
    ul {
      display: flex;
      flex-wrap: wrap;
      margin: 0 -0.625rem;
    }
    a {
      display: flex;
      align-items: center;
      min-width: 44px;
      min-height: 44px;
      padding: 0 0.625rem;
      color: inherit;
      text-decoration: none;

      &:hover {
        text-decoration: underline;
      }
    }
    // The text begins or ends where the page does. Only this button: those in the menu belong to this component as well.
    .colors {
      --mat-button-text-with-icon-horizontal-padding: 0.625rem;

      margin: 0 -0.625rem;
      color: inherit;
      font-weight: 400;
    }
    @media (min-width: 720px) {
      .inside {
        padding-inline: 1.5rem;
      }
    }
  `,
})
export class Footer {
  private readonly info = inject(AppInfo);
  protected readonly theme = inject(Theme);
  protected readonly themes = themes;
  protected readonly chosen = computed(
    () => themes.find(({ value }) => value === this.theme.choice())?.label,
  );

  protected readonly links = computed(() => {
    const { contact, returns, terms, privacy } = this.info.shop().links;
    return [
      { label: 'Contact', address: contact },
      { label: 'Returns', address: returns },
      { label: 'Terms', address: terms },
      { label: 'Privacy', address: privacy },
    ].filter(({ address }) => !!address);
  });
}
