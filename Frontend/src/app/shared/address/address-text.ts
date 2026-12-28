import { Component, computed, input } from '@angular/core';
import { PostalAddress } from '../../api/addresses-api';

const names = new Intl.DisplayNames('en', { type: 'region' });

/** "United States" for "US". */
export function countryName(code: string): string {
  try {
    return names.of(code) ?? code;
  } catch {
    // Not a code at all
    return code;
  }
}

/** An address as it stands on a parcel. */
@Component({
  selector: 'app-address',
  template: `
    @for (line of lines(); track $index) {
      <span>{{ line }}</span>
    }
  `,
  styles: `
    :host {
      display: block;
      overflow-wrap: anywhere;
    }
    span {
      display: block;
    }
  `,
})
export class AddressText {
  readonly address = input.required<PostalAddress>();
  protected readonly lines = computed(() => {
    const { firstName, lastName, line1, line2, city, state, postalCode, country } = this.address();
    const place = [city, [state, postalCode].filter(Boolean).join(' ')].filter(Boolean).join(', ');
    return [`${firstName} ${lastName}`, line1, line2, place, countryName(country)].filter(Boolean);
  });
}
