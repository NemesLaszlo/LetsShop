import { Component, inject } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { MatButton } from '@angular/material/button';
import { firstValueFrom } from 'rxjs';
import { AddressesApi, maxAddresses, SavedAddress } from '../../../api/addresses-api';
import { PageFocus } from '../../../core/page-focus';
import { AddressText } from '../../../shared/address/address-text';
import { ConfirmService } from '../../../shared/dialog/confirm.service';
import { Dialogs } from '../../../shared/dialog/dialogs';
import { formDialog } from '../../../shared/dialog/form-dialog';
import { lastValue } from '../../../shared/last-value';
import { LoadState } from '../../../shared/states/load-state';
import { Toasts } from '../../../shared/toasts';
import { AddressDialog } from './address-dialog';

/** The part of the account page with the saved addresses. */
@Component({
  selector: 'app-addresses-section',
  imports: [AddressText, LoadState, MatButton],
  template: `
    <h2>Addresses</h2>
    <app-load-state [of]="addresses" [hasOld]="!!list()" />
    @if (list(); as saved) {
      @if (saved.length === 0) {
        <p class="muted">You have not saved an address yet. The checkout can save one, too.</p>
      } @else {
        <ul role="list">
          @for (address of saved; track address.id) {
            <li class="panel">
              <app-address [address]="address" />
              @if (address.isDefault) {
                <p class="muted small">Offered first at checkout</p>
              }
              <div>
                <button
                  matButton
                  type="button"
                  [attr.aria-label]="'Change ' + address.line1"
                  (click)="open(address)"
                >
                  Change
                </button>
                <button
                  matButton
                  type="button"
                  [attr.aria-label]="'Delete ' + address.line1"
                  (click)="delete(address)"
                >
                  Delete
                </button>
              </div>
            </li>
          }
        </ul>
      }
      @if (saved.length < max) {
        <button class="add" matButton="outlined" type="button" (click)="open(null)">
          Add an address
        </button>
      } @else {
        <p class="muted">You can save up to {{ max }} addresses. Delete one to add another.</p>
      }
    }
  `,
  styles: `
    :host {
      display: grid;
      gap: 0.75rem;
      max-width: 46rem;
    }
    ul {
      display: grid;
      gap: 0.75rem;
    }
    li {
      display: flex;
      flex-direction: column;
      gap: 0.5rem;
      padding: 1rem 1rem 0.375rem;
    }
    // The buttons of cards next to each other are on one line.
    li div {
      display: flex;
      margin: auto 0 0 -0.75rem;
    }
    .add {
      justify-self: start;
    }
    @media (min-width: 720px) {
      ul {
        grid-template-columns: repeat(2, minmax(0, 1fr));
      }
    }
  `,
})
export class AddressesSection {
  private readonly api = inject(AddressesApi);
  private readonly dialogs = inject(Dialogs);
  private readonly confirm = inject(ConfirmService);
  private readonly pageFocus = inject(PageFocus);
  private readonly toasts = inject(Toasts);

  protected readonly max = maxAddresses;
  protected readonly addresses = rxResource({ stream: () => this.api.list() });
  protected readonly list = lastValue(this.addresses);

  /** Without an address, for a new one. */
  protected async open(address: SavedAddress | null): Promise<void> {
    const config = { ...formDialog, data: address };
    if (!(await this.dialogs.open<boolean>(AddressDialog, config))) return;
    this.toasts.done('Address saved');
    // Another one may have lost its place as the first.
    this.addresses.reload();
  }

  protected async delete({ id, line1 }: SavedAddress): Promise<void> {
    const isSure = await this.confirm.ask({
      title: 'Delete this address?',
      text: `${line1} is not offered at checkout any more. Your orders keep their address.`,
      confirm: 'Delete address',
      danger: true,
    });
    if (!isSure) return;
    try {
      await firstValueFrom(this.api.delete(id), { defaultValue: undefined });
      this.addresses.update((all) => all?.filter((one) => one.id !== id));
      this.toasts.done('Address deleted');
      // The button is gone with its address, so the keyboard goes on at the heading.
      this.pageFocus.focusPage();
    } catch (error) {
      this.toasts.failed(error);
      this.addresses.reload();
    }
  }
}
