import { inject, Injectable } from '@angular/core';
import { map, Observable } from 'rxjs';
import { AppApi, AppDetails } from '../app-api';
import { AppInfoDto } from '../generated';
import { appGetInfoRequest } from '../generated/@angular/common.gen';
import { Server } from './server';

function toDetails(dto: AppInfoDto): AppDetails {
  const { shop, payments } = dto;
  const { contact, terms, privacy, returns } = shop.links;
  return {
    ...dto,
    logo: dto.logo ?? null,
    shop: {
      ...shop,
      links: {
        contact: contact ?? null,
        terms: terms ?? null,
        privacy: privacy ?? null,
        returns: returns ?? null,
      },
    },
    payments: {
      ...payments,
      publishableKey: payments.publishableKey ?? null,
      isTest: payments.isTest ?? null,
    },
  };
}

@Injectable()
export class ServerAppApi extends AppApi {
  private readonly server = inject(Server);

  details(): Observable<AppDetails> {
    return this.server.send(appGetInfoRequest()).pipe(map(toDetails));
  }
}
