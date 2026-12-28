import { Provider } from '@angular/core';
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
import { OrdersApi } from './orders-api';

/**
 * Where the data comes from. Until the server has the endpoints, all of it is demo data in the memory of the page. To
 * replace one, write a class that extends the same abstract class and calls the generated client, and name it here.
 */
export function provideApis(): Provider[] {
  return [
    { provide: AppApi, useClass: DemoAppApi },
    { provide: AccountApi, useClass: DemoAccountApi },
    { provide: CatalogApi, useClass: DemoCatalogApi },
    { provide: BasketApi, useClass: DemoBasketApi },
    { provide: AddressesApi, useClass: DemoAddressesApi },
    { provide: CheckoutApi, useClass: DemoCheckoutApi },
    { provide: OrdersApi, useClass: DemoOrdersApi },
  ];
}
