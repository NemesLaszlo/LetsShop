import { inject, Injectable } from '@angular/core';
import { map, Observable } from 'rxjs';
import { AddressesApi, NewAddress, PostalAddress, SavedAddress } from '../addresses-api';
import { AddressDto, PostalAddressDto } from '../generated';
import {
  addressesChangeRequest,
  addressesCreateRequest,
  addressesDeleteRequest,
  addressesListRequest,
} from '../generated/@angular/common.gen';
import { Server } from './server';

export function toPostalAddress(dto: PostalAddressDto): PostalAddress {
  return { ...dto, line2: dto.line2 ?? null, state: dto.state ?? null };
}

function toSavedAddress(dto: AddressDto): SavedAddress {
  return { ...dto, ...toPostalAddress(dto) };
}

@Injectable()
export class ServerAddressesApi extends AddressesApi {
  private readonly server = inject(Server);

  list(): Observable<SavedAddress[]> {
    return this.server
      .send(addressesListRequest())
      .pipe(map((addresses) => addresses.map(toSavedAddress)));
  }

  create(address: NewAddress): Observable<SavedAddress> {
    return this.server.send(addressesCreateRequest({ body: address })).pipe(map(toSavedAddress));
  }

  update(id: string, address: NewAddress): Observable<SavedAddress> {
    const request = addressesChangeRequest({ path: { id }, body: address });
    return this.server.send(request).pipe(map(toSavedAddress));
  }

  delete(id: string): Observable<void> {
    return this.server.done(addressesDeleteRequest({ path: { id } }));
  }
}
