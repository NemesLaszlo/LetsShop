import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { answerData, Kept, refusal, scenario } from '@services/api/demo/data/scenario';
import { newId } from '../../core/new-id';
import { AddressesApi, maxAddresses, NewAddress, SavedAddress } from '../addresses-api';
import { countries } from './app';

export const annasAddress: SavedAddress = {
  id: 'a1',
  firstName: 'Anna',
  lastName: 'Example',
  line1: '12 Harbor Street',
  line2: 'Apartment 4',
  city: 'Portland',
  state: 'ME',
  postalCode: '04101',
  country: 'US',
  isDefault: true,
};

export const addresses = new Kept<SavedAddress[]>('addresses', () =>
  Array.from({ length: scenario().addresses ?? 2 }, (_, index) =>
    index === 0
      ? annasAddress
      : {
          ...annasAddress,
          id: `a${index + 1}`,
          line1: `${2 * index + 1} Mill Road`,
          line2: null,
          isDefault: false,
        },
  ),
);

export function findAddress(id: string | null): SavedAddress | undefined {
  return addresses.value.find((one) => one.id === id);
}

/** Only one is the default. */
export function saveAddress(address: SavedAddress): SavedAddress {
  const others = addresses.value.map((one) =>
    address.isDefault ? { ...one, isDefault: false } : one,
  );
  const isNew = !findAddress(address.id);
  addresses.value = isNew
    ? [...others, address]
    : others.map((one) => (one.id === address.id ? address : one));
  return address;
}

function checkCountry({ country }: NewAddress): void {
  if (!countries.includes(country)) throw refusal(409, 'CountryNotServed');
}

@Injectable()
export class DemoAddressesApi extends AddressesApi {
  list(): Observable<SavedAddress[]> {
    return answerData(() =>
      scenario().empty
        ? []
        : [...addresses.value].sort((a, b) => Number(b.isDefault) - Number(a.isDefault)),
    );
  }

  create(address: NewAddress): Observable<SavedAddress> {
    return answerData(() => {
      checkCountry(address);
      if (addresses.value.length >= maxAddresses) throw refusal(409, 'AddressLimitReached');
      return saveAddress({ ...address, id: newId() });
    });
  }

  update(id: string, address: NewAddress): Observable<SavedAddress> {
    return answerData(() => {
      checkCountry(address);
      if (!findAddress(id)) throw refusal(404, 'AddressNotFound');
      return saveAddress({ ...address, id });
    });
  }

  delete(id: string): Observable<void> {
    return answerData(() => {
      if (!findAddress(id)) throw refusal(404, 'AddressNotFound');
      addresses.value = addresses.value.filter((one) => one.id !== id);
    });
  }
}
