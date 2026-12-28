import { DialogRef } from '@angular/cdk/dialog';
import { Component, computed, inject } from '@angular/core';
import { MatButton, MatIconButton } from '@angular/material/button';
import { MatIcon } from '@angular/material/icon';
import { RouterLink } from '@angular/router';
import { links } from '@constants/links';
import { CurrentPage } from '../core/current-page';
import { Session } from '../core/session';
import { Avatar } from '../shared/avatar';
import { SignOut } from '../shared/sign-out';
import { AdminMenu } from './admin-menu';
import { NavLinks } from './nav-links';
import { accountEntry, NavigationGroup, shopNavigation } from './navigation';

/** The menu that slides in: everything on a phone, and the names of the icons in the administration on a tablet. */
@Component({
  selector: 'app-drawer',
  imports: [Avatar, MatButton, MatIcon, MatIconButton, NavLinks, RouterLink],
  template: `
    <div class="top">
      @if (session.user(); as user) {
        <app-avatar [name]="user.displayName" />
        <span class="name">{{ user.displayName }}</span>
      } @else {
        <span class="name">Menu</span>
      }
      <button matIconButton type="button" aria-label="Close the menu" (click)="close()">
        <mat-icon svgIcon="close" />
      </button>
    </div>
    <nav aria-label="Menu">
      @for (group of groups(); track group.label) {
        <p class="small muted" [class.visually-hidden]="groups().length === 1">
          {{ group.label }}
        </p>
        <!-- The click comes from a link inside. -->
        <app-nav-links [entries]="group.entries" (click)="close()" />
      }
    </nav>
    <div class="end">
      @if (isAdmin()) {
        <a matButton="outlined" [routerLink]="links.shop" (click)="close()">Back to the shop</a>
      }
      @if (session.user()) {
        <button matButton="outlined" type="button" (click)="close(); signOut.run()">
          Sign out
        </button>
      } @else {
        <a matButton="filled" [routerLink]="links.login" [queryParams]="back()" (click)="close()">
          Sign in
        </a>
      }
    </div>
  `,
  styles: `
    :host {
      display: flex;
      flex-direction: column;
      gap: 0.5rem;
      min-height: 100%;
      padding: 0.375rem 0.75rem 1rem;
    }
    .top {
      display: flex;
      align-items: center;
      gap: 0.75rem;
      padding-left: 0.75rem;
    }
    .name {
      flex: 1;
      min-width: 0;
      overflow: hidden;
      text-overflow: ellipsis;
      white-space: nowrap;
      font-weight: 600;
    }
    p {
      padding: 0.75rem 0.75rem 0.25rem;
    }
    .end {
      display: grid;
      gap: 0.5rem;
      padding: 0.75rem 0.75rem 0;
    }
  `,
})
export class Drawer {
  private readonly ref = inject(DialogRef);
  private readonly page = inject(CurrentPage);
  private readonly admin = inject(AdminMenu);
  protected readonly session = inject(Session);
  protected readonly signOut = inject(SignOut);
  protected readonly links = links;

  protected readonly isAdmin = computed(() => this.page.data().admin ?? false);
  protected readonly back = computed(() => ({ returnUrl: this.page.url() }));
  protected readonly groups = computed<readonly NavigationGroup[]>(() => {
    if (this.isAdmin()) return this.admin.groups();
    const entries = [...shopNavigation];
    if (this.session.user()) entries.push(accountEntry);
    const link = this.admin.start();
    if (link) entries.push({ label: 'Manage the shop', link, icon: 'admin' });
    return [{ label: 'Shop', entries }];
  });

  protected close(): void {
    this.ref.close();
  }
}
