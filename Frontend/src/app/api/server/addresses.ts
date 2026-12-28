import { inject, Injectable } from '@angular/core';
import { map, Observable } from 'rxjs';
import { ApiService } from '@services/api/api.service';
import { AddressDto, PostalAddressDto } from '@services/api/generated';
import {
  addressesChangeRequest,
  addressesCreateRequest,
  addressesDeleteRequest,
  addressesListRequest,
} from '@services/api/generated/@angular/common.gen';
import { AddressesApi, NewAddress, PostalAddress, SavedAddress } from '../addresses-api';

export function toPostalAddress(dto: PostalAddressDto): PostalAddress {
  return { ...dto, line2: dto.line2 ?? null, state: dto.state ?? null };
}

function toSavedAddress(dto: AddressDto): SavedAddress {
  return { ...dto, ...toPostalAddress(dto) };
}

@Injectable()
export class ServerAddressesApi extends AddressesApi {
  private readonly server = inject(ApiService);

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
