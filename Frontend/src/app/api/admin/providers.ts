import { Provider } from '@angular/core';
import { DemoAdminCatalogApi } from '../demo/admin/catalog';
import { DemoAdminDeliveryMethodsApi } from '../demo/admin/delivery-methods';
import { DemoAdminOrdersApi } from '../demo/admin/orders';
import { DemoOverviewApi } from '../demo/admin/overview';
import { DemoUsersApi } from '../demo/admin/users';
import { ServerAdminCatalogApi } from '../server/admin/catalog';
import { ServerAdminDeliveryMethodsApi } from '../server/admin/delivery-methods';
import { ServerAdminOrdersApi } from '../server/admin/orders';
import { ServerOverviewApi } from '../server/admin/overview';
import { AdminCatalogApi } from './catalog-api';
import { AdminDeliveryMethodsApi } from './delivery-methods-api';
import { AdminOrdersApi } from './orders-api';
import { OverviewApi } from './overview-api';
import { UsersApi } from './users-api';

function demo(): Provider[] {
  return [
    { provide: OverviewApi, useClass: DemoOverviewApi },
    { provide: AdminOrdersApi, useClass: DemoAdminOrdersApi },
    { provide: AdminCatalogApi, useClass: DemoAdminCatalogApi },
    { provide: AdminDeliveryMethodsApi, useClass: DemoAdminDeliveryMethodsApi },
  ];
}

function server(): Provider[] {
  return [
    { provide: OverviewApi, useClass: ServerOverviewApi },
    { provide: AdminOrdersApi, useClass: ServerAdminOrdersApi },
    { provide: AdminCatalogApi, useClass: ServerAdminCatalogApi },
    { provide: AdminDeliveryMethodsApi, useClass: ServerAdminDeliveryMethodsApi },
  ];
}

/**
 * For the pages of the administration, loaded together with them. `DEMO_DATA` is a constant of the build, so the application
 * holds only one of the two. They are functions, because a list at the top of the file would stay in the build.
 */
export function provideAdminApis(): Provider[] {
  return [{ provide: UsersApi, useClass: DemoUsersApi }, ...(DEMO_DATA ? demo() : server())];
}
