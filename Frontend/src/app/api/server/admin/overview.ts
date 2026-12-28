import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { OverviewApi, ShopOverview } from '../../admin/overview-api';
import { adminOverviewGetRequest } from '../../generated/@angular/common.gen';
import { Server } from '../server';

@Injectable()
export class ServerOverviewApi extends OverviewApi {
  private readonly server = inject(Server);

  overview(): Observable<ShopOverview> {
    return this.server.send(adminOverviewGetRequest());
  }
}
