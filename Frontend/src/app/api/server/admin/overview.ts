import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiService } from '@services/api/api.service';
import { adminOverviewGetRequest } from '@services/api/generated/@angular/common.gen';
import { OverviewApi, ShopOverview } from '../../admin/overview-api';

@Injectable()
export class ServerOverviewApi extends OverviewApi {
  private readonly server = inject(ApiService);

  overview(): Observable<ShopOverview> {
    return this.server.send(adminOverviewGetRequest());
  }
}
