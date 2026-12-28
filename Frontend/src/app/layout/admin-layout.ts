import { Component, computed, inject, signal } from '@angular/core';
import { MatIconButton } from '@angular/material/button';
import { MatIcon } from '@angular/material/icon';
import { RouterOutlet } from '@angular/router';
import { DialogService } from '@services/dialog/dialog.service';
import { ScreenService } from '@services/screen/screen.service';
import { Breadcrumbs } from '../shared/breadcrumbs';
import { AdminMenu } from './admin-menu';
import { Drawer } from './drawer';
import { NavLinks } from './nav-links';

const key = 'letsshop.admin-menu';

/**
 * The pages of the administration with their menu at the side: with names, or as a rail of icons. A tablet has the rail, and the
 * button above it opens the names. On a phone, the menu of the bar has them.
 */
@Component({
  selector: 'app-admin-layout',
  imports: [Breadcrumbs, MatIcon, MatIconButton, NavLinks, RouterOutlet],
  template: `
    @if (!screen.isPhone()) {
      <nav aria-label="Manage the shop" [class.rail]="rail()">
        <button
          matIconButton
          type="button"
          [attr.aria-label]="toggleName()"
          (click)="screen.isWide() ? toggle() : openNames()"
        >
          <mat-icon svgIcon="menu" />
        </button>
        @for (group of groups(); track group.label) {
          <p class="small muted" [class.line]="rail()">
            <span [class.visually-hidden]="rail()">{{ group.label }}</span>
          </p>
          <app-nav-links [entries]="group.entries" [rail]="rail()" />
        }
      </nav>
    }
    <div class="page">
      <app-breadcrumbs />
      <router-outlet />
    </div>
  `,
  styles: `
    :host {
      flex: 1;
      display: flex;
      align-items: flex-start;
      min-width: 0;
    }
    .page {
      flex: 1;
      align-self: stretch;
      min-width: 0;
      padding: 1.25rem 1rem 2.5rem;
    }
    nav {
      position: sticky;
      top: var(--app-bar);
      flex: none;
      width: 14.5rem;
      max-height: calc(100dvh - var(--app-bar));
      overflow-y: auto;
      padding: 0.75rem;
    }
    .rail {
      width: 4.25rem;
      scrollbar-width: none;
    }
    p {
      padding: 0.75rem 0.75rem 0.25rem;
    }
    .line {
      height: 1px;
      margin: 0.5rem 0;
      padding: 0;
      background: var(--mat-sys-outline-variant);
    }
    @media (min-width: 720px) {
      .page {
        padding: 1.75rem 1.5rem 4rem;
        border-left: 1px solid var(--mat-sys-outline-variant);
      }
    }
    @media (min-width: 1280px) {
      .page {
        padding-inline: 2.5rem;
      }
    }
  `,
})
export class AdminLayout {
  private readonly dialogService = inject(DialogService);
  protected readonly screen = inject(ScreenService);
  protected readonly groups = inject(AdminMenu).groups;

  private readonly closed = signal(this.read());
  protected readonly rail = computed(() => !this.screen.isWide() || this.closed());
  protected readonly toggleName = computed(() =>
    this.rail() ? 'Show the names of the menu' : 'Show only the icons of the menu',
  );

  protected openNames(): void {
    this.dialogService.openSheet(Drawer, { label: 'Menu', from: 'left' });
  }

  protected toggle(): void {
    this.closed.update((closed) => !closed);
    try {
      localStorage.setItem(key, this.closed() ? 'closed' : 'open');
    } catch {
      // Without a storage, it is open again after a reload.
    }
  }

  private read(): boolean {
    try {
      return localStorage.getItem(key) === 'closed';
    } catch {
      return false;
    }
  }
}
