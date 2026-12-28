import { EnvironmentProviders, Provider } from '@angular/core';
import { client } from '@services/api/generated/client.gen';
import { provideHeyApiClient } from '@services/api/generated/client/client.gen';
import { AccountApi } from './account-api';
import { AddressesApi } from './addresses-api';
import { AppApi } from './app-api';
import { BasketApi } from './basket-api';
import { CheckoutApi } from './checkout-api';
import { DemoAccountApi } from './demo/account';
import { OrdersApi } from './orders-api';
import { OwnDataApi } from './own-data-api';
import { ServerAddressesApi } from './server/addresses';
import { ServerAppApi } from './server/app';
import { ServerBasketApi } from './server/basket';
import { ServerCheckoutApi } from './server/checkout';
import { ServerOrdersApi } from './server/orders';
import { ServerOwnDataApi } from './server/own-data';

/** The areas whose abstract class has not moved to `services/api/` yet. The demo puts its own classes in their place. */
export const apiProviders: (Provider | EnvironmentProviders)[] = [
  provideHeyApiClient(client),
  // Demo data also with a server, because it has no accounts yet.
  { provide: AccountApi, useClass: DemoAccountApi },
  { provide: AddressesApi, useClass: ServerAddressesApi },
  { provide: AppApi, useClass: ServerAppApi },
  { provide: BasketApi, useClass: ServerBasketApi },
  { provide: CheckoutApi, useClass: ServerCheckoutApi },
  { provide: OrdersApi, useClass: ServerOrdersApi },
  { provide: OwnDataApi, useClass: ServerOwnDataApi },
];
