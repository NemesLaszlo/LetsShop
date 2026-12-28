import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import {
  AdminDeliveryMethod,
  AdminDeliveryMethodsApi,
  DeliveryMethodChange,
} from '../../admin/delivery-methods-api';
import {
  adminDeliveryMethodsChangeRequest,
  adminDeliveryMethodsCreateRequest,
  adminDeliveryMethodsListRequest,
} from '../../generated/@angular/common.gen';
import { Server } from '../server';

@Injectable()
export class ServerAdminDeliveryMethodsApi extends AdminDeliveryMethodsApi {
  private readonly server = inject(Server);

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
