import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { newId } from '../../core/new-id';
import { AddressesApi, maxAddresses, NewAddress, SavedAddress } from '../addresses-api';
import { answerData, Kept, refusal, scenario } from './scenario';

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

export const addresses = new Kept<SavedAddress[]>('addresses', () => [
  annasAddress,
  { ...annasAddress, id: 'a2', line1: '3 Mill Road', line2: null, isDefault: false },
]);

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

@Injectable()
export class DemoAddressesApi extends AddressesApi {
  list(): Observable<SavedAddress[]> {
    return answerData(() => (scenario().empty ? [] : addresses.value));
  }

  create(address: NewAddress): Observable<SavedAddress> {
    return answerData(() => {
      if (addresses.value.length >= maxAddresses) throw refusal(409, 'AddressLimitReached');
      return saveAddress({ ...address, id: newId() });
    });
  }

  update(id: string, address: NewAddress): Observable<SavedAddress> {
    return answerData(() => {
      if (!findAddress(id)) throw refusal(404, 'AddressNotFound');
      return saveAddress({ ...address, id });
    });
  }

  delete(id: string): Observable<void> {
    return answerData(() => {
      addresses.value = addresses.value.filter((one) => one.id !== id);
    });
  }
}
