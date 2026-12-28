import { Component, computed, effect, inject, signal } from '@angular/core';
import {
  applyWhen,
  email,
  form,
  FormField,
  FormRoot,
  maxLength,
  required,
} from '@angular/forms/signals';
import { MatCheckbox } from '@angular/material/checkbox';
import { MatRadioButton, MatRadioGroup } from '@angular/material/radio';
import { Router } from '@angular/router';
import { links } from '@constants/links';
import { maxAddresses } from '../../api/addresses-api';
import { AppInfo } from '../../core/app-info';
import { Session } from '../../core/session';
import { AddressFields } from '../../shared/address/address-fields';
import { addressRules, emptyAddress } from '../../shared/address/address-form';
import { AddressText } from '../../shared/address/address-text';
import { FormError } from '../../shared/form/form-error';
import { submission } from '../../shared/form/submission';
import { TextField } from '../../shared/form/text-field';
import { SubmitButton } from '../../shared/submit-button';
import { Checkout, Destination, newAddress } from './checkout';

@Component({
  selector: 'app-address-step',
  imports: [
    AddressFields,
    AddressText,
    FormError,
    FormField,
    FormRoot,
    MatCheckbox,
    MatRadioButton,
    MatRadioGroup,
    SubmitButton,
    TextField,
  ],
  template: `
    <form class="stack" [formRoot]="form">
      <app-form-error [form]="form" />
      <app-text-field
        label="Email"
        type="email"
        autocomplete="email"
        plain
        hint="For everything about this order"
        [field]="form.email"
      />
      @if (checkout.addresses().length > 0) {
        <mat-radio-group class="panel choices" aria-label="Address" [formField]="form.addressId">
          @for (saved of checkout.addresses(); track saved.id) {
            <mat-radio-button
              class="choice-row"
              [value]="saved.id"
              [disabled]="!checkout.shipsTo(saved)"
            >
              <app-address [address]="saved" />
              @if (!checkout.shipsTo(saved)) {
                <span class="small">The shop does not ship to this country.</span>
              }
            </mat-radio-button>
          }
          <mat-radio-button class="choice-row" [value]="newAddress"
            >Another address</mat-radio-button
          >
        </mat-radio-group>
      }
      @if (isNew()) {
        <app-address-fields [fields]="form.address" />
        @if (canSave()) {
          <mat-checkbox [formField]="form.save">Save this address for next time</mat-checkbox>
        }
      }
      <div class="actions">
        <app-submit-button [busy]="form().submitting()">Continue to delivery</app-submit-button>
      </div>
    </form>
  `,
  styleUrl: './choices.scss',
})
export class AddressStep {
  protected readonly checkout = inject(Checkout);
  private readonly router = inject(Router);
  private readonly user = inject(Session).user;
  private readonly countries = inject(AppInfo).shop().countries;
  protected readonly newAddress = newAddress;

  private readonly model = signal<Destination>(this.start());
  protected readonly isNew = computed(() => this.model().addressId === newAddress);
  protected readonly canSave = computed(() => this.checkout.addresses().length < maxAddresses);

  protected readonly form = form(
    this.model,
    (path) => {
      required(path.email, { message: 'Enter an email address.' });
      email(path.email, { message: 'Enter a full address, like name@example.com.' });
      maxLength(path.email, 255, { message: 'Use at most 255 characters.' });
      applyWhen(
        path.address,
        ({ valueOf }) => valueOf(path.addressId) === newAddress,
        addressRules(() => this.countries),
      );
    },
    {
      submission: submission(async (destination: Destination) => {
        this.checkout.setDestination(destination);
        await this.router.navigateByUrl(links.checkoutStep('delivery'));
      }),
    },
  );

  constructor() {
    // A phone may throw the page away while somebody looks up a ZIP code in another application.
    effect(() => this.checkout.remember(this.model()));
  }

  private start(): Destination {
    const saved = this.checkout.addresses().filter((one) => this.checkout.shipsTo(one));
    const first = saved[0]?.id ?? newAddress;
    const typed = this.checkout.typed();
    if (typed) {
      const isThere =
        typed.addressId === newAddress || saved.some(({ id }) => id === typed.addressId);
      return isThere ? typed : { ...typed, addressId: first };
    }
    return {
      email: this.user()?.email ?? '',
      // The default address is the first one in the list.
      addressId: first,
      address: emptyAddress(this.countries[0]),
      save: false,
    };
  }
}
