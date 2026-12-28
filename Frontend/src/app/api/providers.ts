import { EnvironmentProviders, Provider } from '@angular/core';
import { AccountApi } from './account-api';
import { AddressesApi } from './addresses-api';
import { AppApi } from './app-api';
import { BasketApi } from './basket-api';
import { CatalogApi } from './catalog-api';
import { CheckoutApi } from './checkout-api';
import { DemoAccountApi } from './demo/account';
import { DemoAddressesApi } from './demo/addresses';
import { DemoAppApi } from './demo/app';
import { DemoBasketApi } from './demo/basket';
import { DemoCatalogApi } from './demo/catalog';
import { DemoCheckoutApi } from './demo/checkout';
import { DemoOrdersApi } from './demo/orders';
import { DemoOwnDataApi } from './demo/own-data';
import { client } from './generated/client.gen';
import { provideHeyApiClient } from './generated/client/client.gen';
import { OrdersApi } from './orders-api';
import { OwnDataApi } from './own-data-api';
import { ServerAddressesApi } from './server/addresses';
import { ServerAppApi } from './server/app';
import { ServerBasketApi } from './server/basket';
import { ServerCatalogApi } from './server/catalog';
import { ServerCheckoutApi } from './server/checkout';
import { ServerOrdersApi } from './server/orders';
import { ServerOwnDataApi } from './server/own-data';

function demo(): Provider[] {
  return [
    { provide: AppApi, useClass: DemoAppApi },
    { provide: CatalogApi, useClass: DemoCatalogApi },
    { provide: BasketApi, useClass: DemoBasketApi },
    { provide: AddressesApi, useClass: DemoAddressesApi },
    { provide: CheckoutApi, useClass: DemoCheckoutApi },
    { provide: OrdersApi, useClass: DemoOrdersApi },
    { provide: OwnDataApi, useClass: DemoOwnDataApi },
  ];
}

function server(): (Provider | EnvironmentProviders)[] {
  return [
    provideHeyApiClient(client),
    { provide: AppApi, useClass: ServerAppApi },
    { provide: CatalogApi, useClass: ServerCatalogApi },
    { provide: BasketApi, useClass: ServerBasketApi },
    { provide: AddressesApi, useClass: ServerAddressesApi },
    { provide: CheckoutApi, useClass: ServerCheckoutApi },
    { provide: OrdersApi, useClass: ServerOrdersApi },
    { provide: OwnDataApi, useClass: ServerOwnDataApi },
  ];
}

/**
 * Where the data comes from: from the memory of the page, or from the server. `DEMO_DATA` is a constant of the build, so the
 * application holds only one of the two. They are functions, because a list at the top of the file would stay in the build.
 */
export function provideApis(): (Provider | EnvironmentProviders)[] {
  return [
    // Demo data in both cases, because the server has no accounts yet.
    { provide: AccountApi, useClass: DemoAccountApi },
    ...(DEMO_DATA ? demo() : server()),
  ];
}
