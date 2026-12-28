import { Component, computed, inject } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { MatDivider } from '@angular/material/divider';
import { MatIcon } from '@angular/material/icon';
import { MatMenu, MatMenuItem, MatMenuTrigger } from '@angular/material/menu';
import { RouterLink } from '@angular/router';
import { links } from '@constants/links';
import { CurrentPage } from '../core/current-page';
import { Session } from '../core/session';
import { Avatar } from '../shared/avatar';
import { SignOut } from '../shared/sign-out';
import { AdminMenu } from './admin-menu';

/** Behind the name of the signed-in user, from the tablet on. A visitor sees "Sign in" in its place. */
@Component({
  selector: 'app-user-menu',
  imports: [
    Avatar,
    MatButton,
    MatDivider,
    MatIcon,
    MatMenu,
    MatMenuItem,
    MatMenuTrigger,
    RouterLink,
  ],
  template: `
    @if (session.user(); as user) {
      <button
        matButton
        class="person"
        type="button"
        [attr.aria-label]="'Menu of ' + user.displayName"
        [matMenuTriggerFor]="menu"
      >
        <span class="inside">
          <app-avatar [name]="user.displayName" />
          <span class="name">{{ user.displayName }}</span>
        </span>
      </button>
      <mat-menu #menu="matMenu" xPosition="before">
        <a mat-menu-item [routerLink]="links.orders">
          <mat-icon svgIcon="orders" />
          <span>Orders</span>
        </a>
        <a mat-menu-item [routerLink]="links.account">
          <mat-icon svgIcon="account" />
          <span>Your account</span>
        </a>
        @if (admin.start(); as start) {
          <a mat-menu-item [routerLink]="start">
            <mat-icon svgIcon="admin" />
            <span>Manage the shop</span>
          </a>
        }
        <mat-divider />
        <button mat-menu-item type="button" (click)="signOut.run()">
          <mat-icon svgIcon="sign-out" />
          <span>Sign out</span>
        </button>
      </mat-menu>
    } @else {
      <a matButton="outlined" [routerLink]="links.login" [queryParams]="back()">Sign in</a>
    }
  `,
  styles: `
    // Not every button, because those in the menu belong to this component as well.
    .person {
      padding: 0 0.5rem;
    }
    .inside {
      display: flex;
      align-items: center;
      gap: 0.5rem;
    }
    .name {
      max-width: 9rem;
      overflow: hidden;
      text-overflow: ellipsis;
    }
  `,
})
export class UserMenu {
  private readonly page = inject(CurrentPage);
  protected readonly session = inject(Session);
  protected readonly admin = inject(AdminMenu);
  protected readonly signOut = inject(SignOut);
  protected readonly links = links;
  protected readonly back = computed(() => ({ returnUrl: this.page.url() }));
}
