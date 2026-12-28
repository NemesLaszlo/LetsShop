import { HttpErrorResponse, provideHttpClient, withInterceptors } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting,
  TestRequest,
} from '@angular/common/http/testing';
import { Provider, Type } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Observable } from 'rxjs';
import { AppError } from '../../core/http/app-error';
import { errorInterceptor } from '../../core/http/error-interceptor';
import { Session } from '../../core/session';
import { NewAddress } from '../../api/addresses-api';
import { NewOrder } from '../../api/checkout-api';
import { ServerAddressesApi } from '../../api/server/addresses';
import { ServerAdminCatalogApi } from '../../api/server/admin/catalog';
import { ServerAdminOrdersApi } from '../../api/server/admin/orders';
import { ServerAppApi } from '../../api/server/app';
import { ServerBasketApi } from '../../api/server/basket';
import { ServerCheckoutApi } from '../../api/server/checkout';
import { ServerOrdersApi } from '../../api/server/orders';
import { ServerOwnDataApi } from '../../api/server/own-data';
import type { AdminOrderDto, OrderDto, PostalAddressDto } from './generated';
import { client } from './generated/client.gen';
import { provideHeyApiClient } from './generated/client/client.gen';
import { ProductsApiService } from './products-api.service';

const address: PostalAddressDto = {
  firstName: 'Anna',
  lastName: 'Example',
  line1: '12 Harbor Street',
  city: 'Portland',
  postalCode: '04101',
  country: 'US',
};
const order: OrderDto = {
  id: 'o1',
  number: 100_001,
  createdAt: '2026-12-27T10:00:00Z',
  status: 'PendingPayment',
  items: [
    { productId: 'p1', name: 'Tent', brand: 'North', unitPrice: 1099, quantity: 2 },
    { productId: 'p2', name: 'Cup', brand: 'North', unitPrice: 5, quantity: 1, pictureId: 'pic' },
  ],
  subtotal: 2203,
  deliveryPrice: 0,
  total: 2203,
  refundedAmount: 0,
  email: 'anna@example.com',
  address,
  deliveryMethod: 'Standard',
  deliveryTime: '3 to 5 days',
  reservedUntil: '2026-12-27T10:30:00Z',
  canPay: true,
  canCancel: true,
  refunds: [{ id: 'r1', amount: 5, status: 'Pending', createdAt: '2026-12-28T08:00:00Z' }],
  isDemo: false,
};

describe('the classes that ask the server', () => {
  let requests: HttpTestingController;

  function create<T>(type: Type<T>): T {
    const providers: Provider[] = [type, { provide: Session, useValue: { ended: vi.fn() } }];
    TestBed.configureTestingModule({
      providers: [
        providers,
        provideHttpClient(withInterceptors([errorInterceptor])),
        provideHttpClientTesting(),
        provideHeyApiClient(client),
      ],
    });
    requests = TestBed.inject(HttpTestingController);
    return TestBed.inject(type);
  }

  /** Answers the one request that `call` makes, and returns the request with what the page gets. */
  function exchange<T>(call: Observable<T>, answer: object | null) {
    const received = vi.fn<(value: T) => void>();
    call.subscribe(received);
    const sent: TestRequest = requests.expectOne(() => true);
    sent.flush(answer);
    expect(received).toHaveBeenCalledOnce();
    return { sent: sent.request, value: received.mock.calls[0][0] };
  }

  afterEach(() => requests.verify());

  it('asks for a page by the items before it, and leaves out what nobody chose', () => {
    const query = {
      page: 3,
      pageSize: 12,
      search: 'tent & rope',
      orderBy: 'Price',
      ascending: false,
    } as const;
    const { sent, value } = exchange(create(ProductsApiService).list(query), {
      offset: 24,
      count: 12,
      totalItemCount: 25,
      items: [{ id: 'p1', name: 'Tent', price: 1, brand: 'B', type: 'T', availability: 'InStock' }],
    });
    const { pathname, searchParams } = new URL(sent.urlWithParams, 'https://shop.example');
    expect(pathname).toBe('/api/products');
    expect(Object.fromEntries(searchParams)).toEqual({
      Search: 'tent & rope',
      OrderBy: 'Price',
      OrderByAsc: 'false',
      Offset: '24',
      Count: '12',
    });
    expect(value).toMatchObject({ page: 3, pageSize: 12, total: 25 });
    expect(value.items[0].pictureId).toBeNull();
  });

  it('turns the times of an order into dates and what is missing into null', () => {
    const { value } = exchange(create(ServerOrdersApi).order('o1'), order);
    expect(value.createdAt).toEqual(new Date(Date.UTC(2026, 11, 27, 10)));
    expect(value.reservedUntil).toEqual(new Date(Date.UTC(2026, 11, 27, 10, 30)));
    expect(value.refunds[0].createdAt).toEqual(new Date(Date.UTC(2026, 11, 28, 8)));
    expect(value.address).toMatchObject({ line2: null, state: null });
    expect(value.items.map(({ pictureId }) => pictureId)).toEqual([null, 'pic']);
    expect(value).toMatchObject({ trackingNumber: null, paymentError: null });
  });

  it('does the same for what only the administration sees of an order', () => {
    const createdAt = '2026-12-27T11:00:00Z';
    const dispute = {
      id: 'd1',
      orderId: 'o1',
      orderNumber: 100_001,
      status: 'needs_response',
      reason: 'fraudulent',
      amount: 2203,
      createdAt,
    };
    const dto: AdminOrderDto = {
      ...order,
      reservedUntil: null,
      buyer: 'Anna Example',
      refunds: [
        { id: 'r1', amount: 5, status: 'Pending', source: 'Admin', reason: 'Broken', createdAt },
      ],
      disputes: [{ ...dispute, dueBy: '2027-01-05T00:00:00Z' }, dispute],
      history: [{ id: 'e1', type: 'Paid', actor: 'Stripe', createdAt }],
      refundable: 2198,
      openAttention: [{ id: 'a1', text: 'Look at this', createdAt }],
    };
    const { value } = exchange(create(ServerAdminOrdersApi).order('o1'), dto);
    const time = new Date(createdAt);
    expect(value).toMatchObject({
      buyer: 'Anna Example',
      reservedUntil: null,
      isLive: null,
      refundable: 2198,
      paymentUrl: null,
    });
    expect(value.refunds[0]).toMatchObject({ administrator: null, createdAt: time });
    expect(value.history[0]).toMatchObject({ note: null, administrator: null, createdAt: time });
    expect(value.openAttention[0].createdAt).toEqual(time);
    expect(value.disputes.map(({ dueBy }) => dueBy)).toEqual([new Date('2027-01-05'), null]);
  });

  it('fills what the shop has not set up', () => {
    const { sent, value } = exchange(create(ServerAppApi).details(), {
      name: 'LetsShop',
      version: '2.0.0',
      demo: false,
      shop: {
        currency: 'usd',
        currencyDigits: 2,
        countries: ['US'],
        reservationMinutes: 30,
        links: { terms: 'https://example.com/terms' },
      },
      payments: { mode: 'NotConfigured' },
      pictures: { maxUploadBytes: 1, maxPictures: 8 },
      mail: false,
    });
    expect(sent.url).toBe('/api/app');
    expect(value.logo).toBeNull();
    expect(value.shop.currency).toBe('usd');
    expect(value.shop.links).toEqual({
      contact: null,
      terms: 'https://example.com/terms',
      privacy: null,
      returns: null,
    });
    expect(value.payments).toEqual({ mode: 'NotConfigured', publishableKey: null, isTest: null });
  });

  it('sends a change as JSON to the address of the item', () => {
    const { sent, value } = exchange(create(ServerBasketApi).setQuantity('p/1', 3), {
      items: [
        { productId: 'p/1', name: 'Cup', unitPrice: 5, quantity: 3, lineTotal: 15, available: 9 },
      ],
      subtotal: 15,
    });
    expect([sent.method, sent.url]).toEqual(['PUT', '/api/basket/items/p%2F1']);
    expect(sent.headers.get('Content-Type')).toBe('application/json');
    expect(sent.body).toEqual({ quantity: 3 });
    expect(value.items[0]).toMatchObject({ pictureId: null, problem: null });
  });

  it('sends an order with everything that the page has collected', () => {
    const wanted: NewOrder = {
      checkoutId: 'c1',
      email: 'anna@example.com',
      addressId: null,
      address: { ...address, line2: null, state: null },
      saveAddress: true,
      deliveryMethodId: 'd1',
      expectedTotal: 2203,
    };
    const { sent, value } = exchange(create(ServerCheckoutApi).placeOrder(wanted), order);
    expect([sent.method, sent.url]).toEqual(['POST', '/api/orders']);
    expect(sent.body).toEqual(wanted);
    expect(value.number).toBe(100_001);
  });

  it('knows that an answer can be empty', () => {
    const { sent, value } = exchange(create(ServerAddressesApi).delete('a1'), null);
    expect([sent.method, sent.url]).toEqual(['DELETE', '/api/addresses/a1']);
    expect(sent.body).toBeNull();
    expect(value).toBeUndefined();
  });

  it('sends a picture as a form, whose header only the browser can write', () => {
    const picture = new Blob(['picture'], { type: 'image/png' });
    const { sent } = exchange(create(ServerAdminCatalogApi).addPicture('p1', picture), {});
    expect(sent.url).toBe('/api/admin/products/p1/pictures');
    expect(sent.headers.has('Content-Type')).toBe(false);
    expect((sent.body as FormData).get('picture')).toBeInstanceOf(Blob);
  });

  it('uses the requests for brands or those for types', () => {
    const api = create(ServerAdminCatalogApi);
    expect(exchange(api.names('brands'), []).sent.url).toBe('/api/admin/brands');
    const { sent } = exchange(api.rename('product-types', 't1', 'Tents'), {
      id: 't1',
      name: 'Tents',
    });
    expect([sent.method, sent.url]).toEqual(['PUT', '/api/admin/product-types/t1']);
  });

  it('gives the page the error of the server', () => {
    const failed = vi.fn<(error: AppError) => void>();
    create(ServerBasketApi).add('p1', 5).subscribe({ error: failed });
    requests
      .expectOne('/api/basket/items')
      .flush(
        { requestId: '1', error: 'NotEnoughStock', details: { available: 2 } },
        { status: 409, statusText: 'Conflict' },
      );
    const [error] = failed.mock.calls[0];
    expect(error).toBeInstanceOf(AppError);
    expect(error).toMatchObject({ code: 'NotEnoughStock', details: { available: 2 } });
  });

  it('cancels a request when the page asks for something else', () => {
    const waiting = create(ServerAddressesApi).list().subscribe();
    const sent = requests.expectOne('/api/addresses');
    waiting.unsubscribe();
    expect(sent.cancelled).toBe(true);
  });

  it('loads the own data as a file, and reads the error when that fails', async () => {
    const api = create(ServerOwnDataApi);
    const file = new Blob(['zip']);
    const received = vi.fn();
    api.download().subscribe(received);
    const sent = requests.expectOne('/api/customers/me/export');
    expect(sent.request.responseType).toBe('blob');
    sent.flush(file);
    expect(received).toHaveBeenCalledExactlyOnceWith({ name: 'my-data.zip', content: file });

    const failed = vi.fn<(error: AppError) => void>();
    api.download().subscribe({ error: failed });
    const body = JSON.stringify({ requestId: 'abc', error: 'TooManyRequests' });
    requests
      .expectOne('/api/customers/me/export')
      .flush(new Blob([body]), { status: 429, statusText: 'Too Many Requests' });
    await vi.waitFor(() => expect(failed).toHaveBeenCalledOnce());
    const [error] = failed.mock.calls[0];
    expect(error).toMatchObject({ code: 'TooManyRequests', requestId: 'abc' });
    expect(error.cause).toBeInstanceOf(HttpErrorResponse);
  });

  it('writes the address of a picture itself, because no page asks for one with a request', () => {
    const url = create(ProductsApiService).pictureUrl('pic', 800);
    expect(url).toBe('/api/pictures/pic/800');
  });

  it('takes a saved address as it is typed', () => {
    const typed: NewAddress = { ...address, line2: 'Floor 2', state: 'ME', isDefault: true };
    const { sent, value } = exchange(create(ServerAddressesApi).create(typed), {
      ...typed,
      id: 'a1',
    });
    expect(sent.body).toEqual(typed);
    expect(value).toEqual({ ...typed, id: 'a1' });
  });
});
