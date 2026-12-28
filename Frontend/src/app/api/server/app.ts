import { inject, Injectable } from '@angular/core';
import { map, Observable } from 'rxjs';
import { ApiService } from '@services/api/api.service';
import { AppInfoDto } from '@services/api/generated';
import { appGetInfoRequest } from '@services/api/generated/@angular/common.gen';
import { AppApi, AppDetails } from '../app-api';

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
  private readonly server = inject(ApiService);

  details(): Observable<AppDetails> {
    return this.server.send(appGetInfoRequest()).pipe(map(toDetails));
  }
}
