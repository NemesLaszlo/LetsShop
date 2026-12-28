import { Provider } from '@angular/core';
import { DemoAdminCatalogApi } from '../demo/admin/catalog';
import { DemoAdminDeliveryMethodsApi } from '../demo/admin/delivery-methods';
import { DemoAdminOrdersApi } from '../demo/admin/orders';
import { DemoOverviewApi } from '../demo/admin/overview';
import { DemoUsersApi } from '../demo/admin/users';
import { AdminCatalogApi } from './catalog-api';
import { AdminDeliveryMethodsApi } from './delivery-methods-api';
import { AdminOrdersApi } from './orders-api';
import { OverviewApi } from './overview-api';
import { UsersApi } from './users-api';

/** The same as `provideApis` for the pages of the administration, loaded together with them. */
export function provideAdminApis(): Provider[] {
  return [
    { provide: OverviewApi, useClass: DemoOverviewApi },
    { provide: AdminOrdersApi, useClass: DemoAdminOrdersApi },
    { provide: AdminCatalogApi, useClass: DemoAdminCatalogApi },
    { provide: AdminDeliveryMethodsApi, useClass: DemoAdminDeliveryMethodsApi },
    { provide: UsersApi, useClass: DemoUsersApi },
  ];
}
