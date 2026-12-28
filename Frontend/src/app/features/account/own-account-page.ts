import { Component, inject } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { Session } from '../../core/session';
import { formDialog } from '../../shared/dialog/form-dialog';
import { Toasts } from '../../shared/toasts';
import { AddressesSection } from './addresses/addresses-section';
import { DeleteAccountDialog } from './delete-account-dialog';
import { OwnDataSection } from './own-data-section';

/** The account of the signed-in user: what they sign in with, and the addresses for their orders. */
@Component({
  selector: 'app-own-account-page',
  imports: [AddressesSection, MatButton, OwnDataSection],
  template: `
    <div class="page-head"><h1>Your account</h1></div>
    @if (session.user(); as user) {
      <dl class="panel">
        <div>
          <dt class="small muted">User name</dt>
          <dd>{{ user.userName }}</dd>
        </div>
        <div>
          <dt class="small muted">Email</dt>
          <dd>{{ user.email ?? 'None' }}</dd>
        </div>
      </dl>
      <app-addresses-section />
      <app-own-data-section />
      <section>
        <h2>Delete your account</h2>
        <p class="muted">
          Your login, your basket and your saved addresses are deleted. The shop keeps your orders
          for its accounts.
        </p>
        <button class="danger" matButton="outlined" type="button" (click)="deleteAccount()">
          Delete account
        </button>
      </section>
    }
  `,
  styles: `
    dl {
      display: grid;
      gap: 1rem;
      max-width: 46rem;
      padding: 1rem;
    }
    dd {
      overflow-wrap: anywhere;
    }
    app-addresses-section,
    app-own-data-section {
      margin-top: 2rem;
    }
    section {
      display: grid;
      justify-items: start;
      gap: 0.5rem;
      max-width: 46rem;
      margin-top: 2rem;
    }
    button {
      margin-top: 0.5rem;
    }
    @media (min-width: 720px) {
      dl {
        grid-template-columns: repeat(2, minmax(0, 1fr));
        padding: 1.5rem;
      }
    }
  `,
})
export class OwnAccountPage {
  protected readonly session = inject(Session);
  private readonly dialog = inject(MatDialog);
  private readonly toasts = inject(Toasts);

  protected deleteAccount(): void {
    this.dialog
      .open<DeleteAccountDialog, void, boolean>(DeleteAccountDialog, formDialog)
      .afterClosed()
      .subscribe((deleted) => {
        // The session has already led to the shop.
        if (deleted) this.toasts.done('Your account was deleted');
      });
  }
}
