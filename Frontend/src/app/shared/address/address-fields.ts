import { Component, computed, inject, input } from '@angular/core';
import { FieldTree } from '@angular/forms/signals';
import { AppInfo } from '../../core/app-info';
import { SelectField } from '../form/select-field';
import { TextField } from '../form/text-field';
import { AddressForm } from './address-form';
import { countryName } from './address-text';

/** The fields of an address, for the checkout and for the saved ones. The rules are `addressRules`. */
@Component({
  selector: 'app-address-fields',
  imports: [SelectField, TextField],
  template: `
    <app-text-field label="First name" autocomplete="given-name" [field]="fields().firstName" />
    <app-text-field label="Last name" autocomplete="family-name" [field]="fields().lastName" />
    <app-text-field
      class="wide"
      label="Street and number"
      autocomplete="address-line1"
      [field]="fields().line1"
    />
    <app-text-field
      class="wide"
      label="Apartment or floor (optional)"
      autocomplete="address-line2"
      [field]="fields().line2"
    />
    <app-text-field label="City" autocomplete="address-level2" [field]="fields().city" />
    <app-text-field
      label="State or region (optional)"
      autocomplete="address-level1"
      [field]="fields().state"
    />
    <app-text-field
      label="ZIP or postal code"
      autocomplete="postal-code"
      plain
      [field]="fields().postalCode"
    />
    <app-select-field label="Country" [choices]="countries()" [field]="fields().country" />
  `,
  styles: `
    :host {
      display: grid;
      grid-template-columns: minmax(0, 1fr);
      gap: 1rem;
    }
    @media (min-width: 720px) {
      :host {
        grid-template-columns: repeat(2, minmax(0, 1fr));
      }
      .wide {
        grid-column: 1 / -1;
      }
    }
  `,
})
export class AddressFields {
  private readonly info = inject(AppInfo);
  readonly fields = input.required<FieldTree<AddressForm>>();
  protected readonly countries = computed(() =>
    this.info
      .shop()
      .countries.map((code) => ({ value: code, label: countryName(code) }))
      .sort((a, b) => a.label.localeCompare(b.label, 'en')),
  );
}
