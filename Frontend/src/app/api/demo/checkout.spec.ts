import { TestBed } from '@angular/core/testing';
import { firstValueFrom } from 'rxjs';
import { NewOrder } from '../checkout-api';
import { annasAddress } from './addresses';
import { setBasketLines } from './basket';
import { DemoCheckoutApi } from './checkout';
import { goods } from './goods';
import { findOrder } from './order-book';
import { changeScenario } from './scenario';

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
    expect(stock()).toBe(before);
  });

  it('refuses a total that is not the current one and changes nothing', async () => {
    const before = stock();
    const order = await request(api, { expectedTotal: 1 });
    await expect(firstValueFrom(api.placeOrder(order))).rejects.toMatchObject({
      code: 'TotalChanged',
    });
    expect(stock()).toBe(before);
  });
});
