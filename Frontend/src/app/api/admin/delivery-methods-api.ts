import { Observable } from 'rxjs';
import { DeliveryMethod } from '../checkout-api';

/** Switched off instead of deleted, because orders name it. */
export interface AdminDeliveryMethod extends DeliveryMethod {
  isActive: boolean;
  /** Its place in the list of the checkout. */
  position: number;
}

export type DeliveryMethodChange = Omit<AdminDeliveryMethod, 'id'>;

export abstract class AdminDeliveryMethodsApi {
  /** Also those that are switched off. */
  abstract list(): Observable<AdminDeliveryMethod[]>;
  abstract create(method: DeliveryMethodChange): Observable<AdminDeliveryMethod>;
  abstract update(id: string, method: DeliveryMethodChange): Observable<AdminDeliveryMethod>;
}
