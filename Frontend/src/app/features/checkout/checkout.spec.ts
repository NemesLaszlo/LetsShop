import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { Observable, of, Subject, throwError } from 'rxjs';
import { BasketService } from '@services/basket/basket.service';
import { ToastService } from '@services/toast/toast.service';
import { AddressesApi } from '../../api/addresses-api';
import { BasketContent } from '../../api/basket-api';
import { CheckoutApi, NewOrder } from '../../api/checkout-api';
import { ErrorCode } from '../../api/error-code';
import { AppInfo } from '../../core/app-info';
import { AppError } from '../../core/http/app-error';
import { Session } from '../../core/session';
import { emptyAddress } from '../../shared/address/address-form';
import { Checkout, Destination, newAddress } from './checkout';

const saved = {
  ...{ firstName: 'Anna', lastName: 'Example', line1: '12 Harbor Street', line2: null },
  ...{ city: 'Portland', state: 'ME', postalCode: '04101', country: 'US' },
  ...{ id: 'a1', isDefault: true },
};
const full: BasketContent = {
  items: [
    {
      productId: 'p1',
      name: 'Longridge 158',
      unitPrice: 42_900,
      pictureId: null,
      quantity: 1,
      lineTotal: 42_900,
      available: 5,
      problem: null,
    },
  ],
  subtotal: 42_900,
};
const standard = { id: 'd2', name: 'Standard', deliveryTime: '', description: '', price: 500 };
const toSaved: Destination = {
  email: ' anna@example.com ',
  addressId: 'a1',
  address: emptyAddress('US'),
  save: false,
};
const toNew: Destination = {
  ...toSaved,
  addressId: newAddress,
  address: { ...emptyAddress('US'), firstName: 'Mei', city: 'Burlington' },
  save: true,
};

describe('Checkout', () => {
  const placeOrder = vi.fn<(order: NewOrder) => Observable<{ id: string }>>();
  const content = signal<BasketContent>(full);
  const mode = signal('Stripe');
  const countries = signal(['US']);
  const failed = vi.fn();
  const done = vi.fn();
  let methods = [standard];
  let addresses = [saved];
  let navigate: ReturnType<typeof vi.fn>;

  async function open(): Promise<Checkout> {
    TestBed.resetTestingModule();
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        Checkout,
        { provide: CheckoutApi, useValue: { placeOrder, deliveryMethods: () => of(methods) } },
        { provide: AddressesApi, useValue: { list: () => of(addresses) } },
        {
          provide: BasketService,
          useValue: { content, load: () => of(content()), refresh: vi.fn() },
        },
        { provide: Session, useValue: { userId: () => 'u1' } },
        { provide: ToastService, useValue: { failed, done } },
        {
          provide: AppInfo,
          useValue: {
            payments: () => ({ mode: mode() }),
            shop: () => ({ countries: countries() }),
            refresh: () => Promise.resolve(),
          },
        },
      ],
    });
    navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true) as never;
    const checkout = TestBed.inject(Checkout);
    await vi.waitUntil(() => checkout.data.hasValue());
    return checkout;
  }
  async function readyToOrder(destination = toSaved): Promise<Checkout> {
    const checkout = await open();
    checkout.setDestination(destination);
    checkout.setDeliveryMethod('d2');
    return checkout;
  }
  const refusal = (code: ErrorCode) => throwError(() => new AppError('conflict', 'No.', { code }));
  const sentIds = () => placeOrder.mock.calls.map(([{ checkoutId }]) => checkoutId);

  beforeEach(() => {
    sessionStorage.clear();
    placeOrder.mockReset().mockReturnValue(of({ id: 'o9' }));
    failed.mockReset();
    content.set(full);
    mode.set('Stripe');
    countries.set(['US']);
    methods = [standard];
    addresses = [saved];
  });

  it('opens one step after the other', async () => {
    const checkout = await open();
    expect(checkout.open()).toBe('address');
    checkout.setDestination(toSaved);
    expect(checkout.open()).toBe('delivery');
    checkout.setDeliveryMethod('d2');
    expect(checkout.open()).toBe('review');
  });

  it('keeps the answers after a reload, and asks again for what is gone', async () => {
    await readyToOrder();
    expect((await open()).open()).toBe('review');
    methods = [];
    expect((await open()).open()).toBe('delivery');
    addresses = [];
    expect((await open()).open()).toBe('address');
  });

  it('does not order for a country that the shop left', async () => {
    const checkout = await readyToOrder(toNew);
    countries.set(['CA']);
    expect(checkout.open()).toBe('address');
  });

  it('orders with a saved address, and leads to the payment', async () => {
    await (await readyToOrder()).placeOrder();
    expect(placeOrder).toHaveBeenCalledExactlyOnceWith({
      checkoutId: expect.any(String) as string,
      email: 'anna@example.com',
      addressId: 'a1',
      address: null,
      saveAddress: false,
      deliveryMethodId: 'd2',
      expectedTotal: 43_400,
    });
    expect(navigate).toHaveBeenCalledWith('/checkout/payment/o9', { replaceUrl: true });
  });

  it.each([
    ['a lost answer', () => throwError(() => new AppError('offline'))],
    ['CheckoutBusy', () => refusal('CheckoutBusy')],
  ])('sends the same checkout again after %s, and a new one after an order', async (_, fail) => {
    const checkout = await readyToOrder();
    placeOrder.mockReturnValueOnce(fail());
    await expect(checkout.placeOrder()).rejects.toThrow();
    await checkout.placeOrder();
    await checkout.placeOrder();
    const [lost, first, second] = sentIds();
    expect(first).toBe(lost);
    expect(second).not.toBe(first);
  });

  it('sends the same checkout after a reload, when the answer was lost', async () => {
    placeOrder.mockReturnValueOnce(throwError(() => new AppError('offline')));
    await expect((await readyToOrder()).placeOrder()).rejects.toThrow();
    await (await open()).placeOrder();
    expect(new Set(sentIds()).size).toBe(1);
  });

  it('starts a new checkout when the old one became an order that is over', async () => {
    const checkout = await readyToOrder();
    placeOrder.mockReturnValueOnce(refusal('CheckoutUsed'));
    await expect(checkout.placeOrder()).rejects.toThrow();
    await checkout.placeOrder();
    expect(new Set(sentIds()).size).toBe(2);
  });

  it('saves a new address with one order only', async () => {
    const checkout = await readyToOrder(toNew);
    await checkout.placeOrder();
    await checkout.placeOrder();
    const [first, second] = placeOrder.mock.calls.map(([order]) => order);
    expect(first).toMatchObject({ addressId: null, saveAddress: true });
    expect(first.address?.city).toBe('Burlington');
    expect(second.saveAddress).toBe(false);
  });

  it('shows the new total after a price has changed', async () => {
    const checkout = await readyToOrder();
    placeOrder.mockReturnValueOnce(refusal('TotalChanged'));
    methods = [{ ...standard, price: 900 }];
    await expect(checkout.placeOrder()).rejects.toThrow();
    expect(checkout.method()?.price).toBe(900);
    // The review is still there and shows the error next to its button.
    expect(failed).not.toHaveBeenCalled();
    await checkout.placeOrder();
    expect(placeOrder.mock.lastCall?.[0].expectedTotal).toBe(43_800);
  });

  it('says why when the review is gone after an error', async () => {
    const checkout = await readyToOrder();
    placeOrder.mockReturnValueOnce(refusal('DeliveryMethodNotFound'));
    methods = [];
    await expect(checkout.placeOrder()).rejects.toThrow();
    expect(failed).toHaveBeenCalledOnce();
  });

  it('takes nobody to the payment who has left the checkout', async () => {
    const answer = new Subject<{ id: string }>();
    placeOrder.mockReturnValue(answer);
    const placed = (await readyToOrder()).placeOrder();
    TestBed.resetTestingModule();
    answer.next({ id: 'o9' });
    answer.complete();
    await placed;
    expect(navigate).not.toHaveBeenCalled();
    expect(done).toHaveBeenCalledOnce();
  });

  it('knows why nothing can be ordered', async () => {
    const checkout = await open();
    expect(checkout.obstacle()).toBeNull();
    content.set({ ...full, items: [{ ...full.items[0], problem: 'LessInStock' }] });
    expect(checkout.obstacle()).toBe('basketProblem');
    content.set({ items: [], subtotal: 0 });
    expect(checkout.obstacle()).toBe('emptyBasket');
    mode.set('NotConfigured');
    expect(checkout.obstacle()).toBe('noPayments');
  });
});
