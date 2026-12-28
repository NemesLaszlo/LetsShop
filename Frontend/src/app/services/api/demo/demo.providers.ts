import { Provider } from '@angular/core';
import { ProductsApiService } from '@services/api/products-api.service';
import { AddressesApi } from '../../../api/addresses-api';
import { AppApi } from '../../../api/app-api';
import { BasketApi } from '../../../api/basket-api';
import { CheckoutApi } from '../../../api/checkout-api';
import { DemoAddressesApi } from '../../../api/demo/addresses';
import { DemoAppApi } from '../../../api/demo/app';
import { DemoBasketApi } from '../../../api/demo/basket';
import { DemoCheckoutApi } from '../../../api/demo/checkout';
import { DemoOrdersApi } from '../../../api/demo/orders';
import { DemoOwnDataApi } from '../../../api/demo/own-data';
import { OrdersApi } from '../../../api/orders-api';
import { OwnDataApi } from '../../../api/own-data-api';
import { DemoProductsApiService } from './demo-products-api.service';

/** Puts the demo classes in the place of the ones that ask the server. Only the environment of the demo names them. */
export const demoProviders: Provider[] = [
  { provide: ProductsApiService, useClass: DemoProductsApiService },
  { provide: AddressesApi, useClass: DemoAddressesApi },
  { provide: AppApi, useClass: DemoAppApi },
  { provide: BasketApi, useClass: DemoBasketApi },
  { provide: CheckoutApi, useClass: DemoCheckoutApi },
  { provide: OrdersApi, useClass: DemoOrdersApi },
  { provide: OwnDataApi, useClass: DemoOwnDataApi },
];
