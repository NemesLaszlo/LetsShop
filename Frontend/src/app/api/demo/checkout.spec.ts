import { TestBed } from '@angular/core/testing';
import { firstValueFrom } from 'rxjs';
import { goods } from '@services/api/demo/data/goods';
import { changeScenario } from '@services/api/demo/data/scenario';
import { NewOrder } from '../checkout-api';
import { annasAddress } from './addresses';
import { setBasketLines } from './basket';
import { DemoCheckoutApi } from './checkout';
import { findOrder } from './order-book';
import { payOrder } from './payments';

const stock = () => goods.value.find(({ id }) => id === 'p1')?.stock ?? 0;

/** One "Longridge 158" for $429.00 with the first delivery method. */
async function request(api: DemoCheckoutApi, change: Partial<NewOrder> = {}): Promise<NewOrder> {
  const [method] = await firstValueFrom(api.deliveryMethods());
  return {
    checkoutId: crypto.randomUUID(),
    email: 'anna@example.com',
    addressId: null,
    address: annasAddress,
    saveAddress: false,
    deliveryMethodId: method.id,
    expectedTotal: 42_900 + method.price,
    ...change,
  };
}

describe('DemoCheckoutApi', () => {
  let api: DemoCheckoutApi;

  beforeEach(() => {
    changeScenario({ user: 'anna' });
    TestBed.configureTestingModule({ providers: [DemoCheckoutApi] });
    api = TestBed.inject(DemoCheckoutApi);
    setBasketLines([{ productId: 'p1', quantity: 1 }]);
  });

  it('takes the goods out of stock once, also when the same request comes twice', async () => {
    const before = stock();
    const order = await request(api);
    const first = await firstValueFrom(api.placeOrder(order));
    const second = await firstValueFrom(api.placeOrder(order));
    expect(second.id).toBe(first.id);
    expect(first.status).toBe('PendingPayment');
    expect(stock()).toBe(before - 1);
  });

  it('cancels the unpaid order before it and puts its goods back', async () => {
    const first = await firstValueFrom(api.placeOrder(await request(api)));
    const before = stock();
    setBasketLines([{ productId: 'p1', quantity: 1 }]);
    await firstValueFrom(api.placeOrder(await request(api)));
    expect(findOrder(first.id).status).toBe('Canceled');
    expect(findOrder(first.id).history.at(-1)?.actor).toBe('Shop');
    expect(stock()).toBe(before);
  });

  it('knows an order again after a reload, but gives back only an unpaid one', async () => {
    const order = await request(api);
    const first = await firstValueFrom(api.placeOrder(order));
    const later = new DemoCheckoutApi();
    expect((await firstValueFrom(later.placeOrder(order))).id).toBe(first.id);
    payOrder(first.id);
    await expect(firstValueFrom(later.placeOrder(order))).rejects.toMatchObject({
      code: 'CheckoutUsed',
    });
  });

  it.each<[Partial<NewOrder>, string]>([
    [{ address: { ...annasAddress, country: 'HU' } }, 'CountryNotServed'],
    [{ address: null, addressId: 'gone' }, 'AddressNotFound'],
    [{ deliveryMethodId: 'gone' }, 'DeliveryMethodNotFound'],
  ])('refuses %o', async (change, code) => {
    const order = await request(api, change);
    await expect(firstValueFrom(api.placeOrder(order))).rejects.toMatchObject({ code });
  });

  it('refuses a total that is not the current one and changes nothing', async () => {
    const before = stock();
    const order = await request(api, { expectedTotal: 1 });
    await expect(firstValueFrom(api.placeOrder(order))).rejects.toMatchObject({
      code: 'TotalChanged',
    });
    expect(stock()).toBe(before);
  });

  it('keeps the unpaid order when the new one is refused for its total', async () => {
    const first = await firstValueFrom(api.placeOrder(await request(api)));
    setBasketLines([{ productId: 'p1', quantity: 1 }]);
    const order = await request(api, { expectedTotal: 1 });
    await expect(firstValueFrom(api.placeOrder(order))).rejects.toThrow();
    expect(findOrder(first.id).status).toBe('PendingPayment');
  });
});
