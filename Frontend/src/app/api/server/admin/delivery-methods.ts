import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiService } from '@services/api/api.service';
import {
  adminDeliveryMethodsChangeRequest,
  adminDeliveryMethodsCreateRequest,
  adminDeliveryMethodsListRequest,
} from '@services/api/generated/@angular/common.gen';
import {
  AdminDeliveryMethod,
  AdminDeliveryMethodsApi,
  DeliveryMethodChange,
} from '../../admin/delivery-methods-api';

@Injectable()
export class ServerAdminDeliveryMethodsApi extends AdminDeliveryMethodsApi {
  private readonly server = inject(ApiService);

  list(): Observable<AdminDeliveryMethod[]> {
    return this.server.send(adminDeliveryMethodsListRequest());
  }

  create(method: DeliveryMethodChange): Observable<AdminDeliveryMethod> {
    return this.server.send(adminDeliveryMethodsCreateRequest({ body: method }));
  }

  update(id: string, method: DeliveryMethodChange): Observable<AdminDeliveryMethod> {
    return this.server.send(adminDeliveryMethodsChangeRequest({ path: { id }, body: method }));
  }
}
