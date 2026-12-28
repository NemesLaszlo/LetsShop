import {
  maxLength,
  pattern,
  required,
  SchemaFn,
  SchemaPath,
  validate,
} from '@angular/forms/signals';
import { PostalAddress } from '../../api/addresses-api';

/** An address while it is typed. A field has no null, so what is left out is an empty text. */
export type AddressForm = Record<keyof PostalAddress, string>;

export function emptyAddress(country = ''): AddressForm {
  return {
    firstName: '',
    lastName: '',
    line1: '',
    line2: '',
    city: '',
    state: '',
    postalCode: '',
    country,
  };
}

export function toAddressForm(address: PostalAddress): AddressForm {
  const { firstName, lastName, line1, line2, city, state, postalCode, country } = address;
  return {
    firstName,
    lastName,
    line1,
    line2: line2 ?? '',
    city,
    state: state ?? '',
    postalCode,
    country,
  };
}

export function toPostalAddress(form: AddressForm): PostalAddress {
  return {
    firstName: form.firstName.trim(),
    lastName: form.lastName.trim(),
    line1: form.line1.trim(),
    line2: form.line2.trim() || null,
    city: form.city.trim(),
    state: form.state.trim() || null,
    postalCode: form.postalCode.trim(),
    country: form.country,
  };
}

function needed(path: SchemaPath<string>, message: string, longest: number): void {
  required(path, { message });
  // Only spaces
  pattern(path, /\S/, { message });
  atMost(path, longest);
}

function atMost(path: SchemaPath<string>, longest: number): void {
  maxLength(path, longest, { message: `Use at most ${longest} characters.` });
}

/** The same limits as on the server. `countries` are those that the shop ships to. */
export function addressRules(countries: () => readonly string[]): SchemaFn<AddressForm> {
  return (path) => {
    needed(path.firstName, 'Enter the first name.', 100);
    needed(path.lastName, 'Enter the last name.', 100);
    needed(path.line1, 'Enter the street and number.', 200);
    atMost(path.line2, 200);
    needed(path.city, 'Enter the city.', 100);
    atMost(path.state, 100);
    needed(path.postalCode, 'Enter the ZIP or postal code.', 20);
    validate(path.country, ({ value }) =>
      countries().includes(value())
        ? undefined
        : { kind: 'country', message: 'Choose a country that the shop ships to.' },
    );
  };
}
