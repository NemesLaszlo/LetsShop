import { Component, inject, signal } from '@angular/core';
import { form, FormField, FormRoot, schema } from '@angular/forms/signals';
import { MatButton } from '@angular/material/button';
import { MatCheckbox } from '@angular/material/checkbox';
import {
  MAT_DIALOG_DATA,
  MatDialogActions,
  MatDialogClose,
  MatDialogContent,
  MatDialogRef,
  MatDialogTitle,
} from '@angular/material/dialog';
import { firstValueFrom } from 'rxjs';
import { AddressesApi, SavedAddress } from '../../../api/addresses-api';
import { AppInfo } from '../../../core/app-info';
import { AddressFields } from '../../../shared/address/address-fields';
import {
  AddressForm,
  addressRules,
  emptyAddress,
  toAddressForm,
  toPostalAddress,
} from '../../../shared/address/address-form';
import { stayOpenWhile } from '../../../shared/dialog/stay-open';
import { FormError } from '../../../shared/form/form-error';
import { submission } from '../../../shared/form/submission';
import { SubmitButton } from '../../../shared/submit-button';

interface Model {
  address: AddressForm;
  isDefault: boolean;
}

/** A new address, or with data an old one to change. Closes with true when it was saved. */
@Component({
  selector: 'app-address-dialog',
  imports: [
    AddressFields,
    FormError,
    FormField,
    FormRoot,
    MatButton,
    MatCheckbox,
    MatDialogActions,
    MatDialogClose,
    MatDialogContent,
    MatDialogTitle,
    SubmitButton,
  ],
  template: `
    <form [formRoot]="form">
      <h2 mat-dialog-title>{{ old ? 'Change address' : 'Add an address' }}</h2>
      <mat-dialog-content>
        <app-form-error [form]="form" />
        <app-address-fields [fields]="form.address" />
        <mat-checkbox [formField]="form.isDefault">Offer this one first at checkout</mat-checkbox>
      </mat-dialog-content>
      <mat-dialog-actions align="end">
        <button matButton type="button" mat-dialog-close [disabled]="form().submitting()">
          Cancel
        </button>
        <app-submit-button [busy]="form().submitting()">Save</app-submit-button>
      </mat-dialog-actions>
    </form>
  `,
  styles: `
    mat-dialog-content {
      display: grid;
      gap: 1rem;
      // Room for the label of the first field, which stands on its edge
      padding-top: 0.5rem !important;
    }
  `,
})
export class AddressDialog {
  private readonly api = inject(AddressesApi);
  private readonly dialog = inject<MatDialogRef<AddressDialog, boolean>>(MatDialogRef);
  private readonly countries = inject(AppInfo).shop().countries;
  protected readonly old = inject<SavedAddress | null>(MAT_DIALOG_DATA);

  private readonly model = signal<Model>({
    address: this.old ? toAddressForm(this.old) : emptyAddress(this.countries[0]),
    isDefault: this.old?.isDefault ?? false,
  });
  protected readonly form = form(
    this.model,
    schema<Model>((path) => addressRules(() => this.countries)(path.address)),
    {
      submission: submission(async ({ address, isDefault }: Model) => {
        const value = { ...toPostalAddress(address), isDefault };
        const request = this.old ? this.api.update(this.old.id, value) : this.api.create(value);
        await firstValueFrom(request);
        this.dialog.close(true);
      }),
    },
  );

  constructor() {
    // Closed now, the list would not show what is about to be saved.
    stayOpenWhile(() => this.form().submitting());
  }
}
