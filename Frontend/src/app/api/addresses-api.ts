import { Observable } from 'rxjs';

export interface PostalAddress {
  firstName: string;
  lastName: string;
  line1: string;
  line2: string | null;
  city: string;
  state: string | null;
  postalCode: string;
  /** A code such as "US". */
  country: string;
}

export interface NewAddress extends PostalAddress {
  /** The one that the checkout offers first. */
  isDefault: boolean;
}

export interface SavedAddress extends NewAddress {
  id: string;
}

/** With so many, the checkout does not offer to save another one. */
export const maxAddresses = 10;

export abstract class AddressesApi {
  abstract list(): Observable<SavedAddress[]>;
  abstract create(address: NewAddress): Observable<SavedAddress>;
  abstract update(id: string, address: NewAddress): Observable<SavedAddress>;
  abstract delete(id: string): Observable<void>;
}
