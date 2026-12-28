import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { answerData, refusal, scenario } from '@services/api/demo/data/scenario';
import { newId } from '../../../core/new-id';
import {
  AdminDeliveryMethod,
  AdminDeliveryMethodsApi,
  DeliveryMethodChange,
} from '../../admin/delivery-methods-api';
import { deliveryMethods } from '../delivery-methods';

@Injectable()
export class DemoAdminDeliveryMethodsApi extends AdminDeliveryMethodsApi {
  list(): Observable<AdminDeliveryMethod[]> {
    return answerData(() =>
      scenario().empty ? [] : [...deliveryMethods.value].sort((a, b) => a.position - b.position),
    );
  }

  create(method: DeliveryMethodChange): Observable<AdminDeliveryMethod> {
    return answerData(() => {
      const created = { ...method, id: newId() };
      deliveryMethods.value = [...deliveryMethods.value, created];
      return created;
    });
  }

  update(id: string, method: DeliveryMethodChange): Observable<AdminDeliveryMethod> {
    return answerData(() => {
      if (!deliveryMethods.value.some((one) => one.id === id)) {
        throw refusal(404, 'DeliveryMethodNotFound');
      }
      const changed = { ...method, id };
      deliveryMethods.value = deliveryMethods.value.map((one) => (one.id === id ? changed : one));
      return changed;
    });
  }
}
