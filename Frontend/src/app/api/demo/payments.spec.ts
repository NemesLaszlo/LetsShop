import { TestBed } from '@angular/core/testing';
import { firstValueFrom, Observable } from 'rxjs';
import { goods } from '@services/api/demo/data/goods';
import { changeScenario, StripePayment } from '@services/api/demo/data/scenario';
import { basketLines, setBasketLines } from './basket';
import { changeOrder, findOrder, orders } from './order-book';
import { DemoOrdersApi } from './orders';

const refusalOf = (request: Observable<unknown>) =>
  firstValueFrom(request).then(
    () => null,
    (error: { code: string }) => error.code,
  );
/** What the stand-in for Stripe keeps. */
const atStripe = (payment: StripePayment) =>
  sessionStorage.setItem('letsshop.demo.stripe', JSON.stringify({ demo_o1: payment }));

describe('the payments of the demo', () => {
  let api: DemoOrdersApi;

  beforeEach(() => {
    sessionStorage.clear();
    changeScenario({ user: 'anna', payments: 'Demo' });
    TestBed.configureTestingModule({ providers: [DemoOrdersApi] });
    api = TestBed.inject(DemoOrdersApi);
    // The book is kept between the tests.
    orders();
    changeOrder('o1', ['PendingPayment', 'Paid', 'Canceled'], () => ({
      status: 'PendingPayment',
      isDemo: true,
      paymentError: null,
      failedTries: 0,
      refunds: [],
      refundedAmount: 0,
      reservedUntil: new Date(Date.now() + 60_000),
    }));
  });
  const asStripeOrder = () => {
    changeScenario({ payments: 'Stripe' });
    changeOrder('o1', ['PendingPayment'], () => ({ isDemo: false }));
  };

  it('pays once', async () => {
    expect((await firstValueFrom(api.payDemo('o1', 'Succeed'))).status).toBe('Paid');
    expect(await refusalOf(api.payDemo('o1', 'Succeed'))).toBe('OrderWrongStatus');
  });

  it('cancels the order after ten declined tries', async () => {
    for (let tries = 1; tries < 10; tries++) {
      const order = await firstValueFrom(api.payDemo('o1', 'Decline'));
      expect(order).toMatchObject({ canPay: true, paymentError: 'Your card was declined.' });
    }
    expect((await firstValueFrom(api.payDemo('o1', 'Decline'))).status).toBe('Canceled');
  });

  it('simulates nothing in a shop with Stripe', async () => {
    asStripeOrder();
    expect(await refusalOf(api.payDemo('o1', 'Succeed'))).toBe('NotFound');
  });

  it('knows only from Stripe whether an order is paid', async () => {
    asStripeOrder();
    expect((await firstValueFrom(api.refreshPayment('o1'))).status).toBe('PendingPayment');
    atStripe({ status: 'failed', error: 'No.', tries: 1 });
    expect(await firstValueFrom(api.refreshPayment('o1'))).toMatchObject({ paymentError: 'No.' });
    atStripe({ status: 'succeeded', tries: 2 });
    expect((await firstValueFrom(api.refreshPayment('o1'))).status).toBe('Paid');
  });

  it('does not cancel what is paid, and waits for a bank', async () => {
    asStripeOrder();
    atStripe({ status: 'processing', tries: 1 });
    expect(await refusalOf(api.cancel('o1'))).toBe('PaymentInProgress');
    expect(await refusalOf(api.startPayment('o1'))).toBe('PaymentInProgress');
    atStripe({ status: 'succeeded', tries: 1 });
    expect(await refusalOf(api.cancel('o1'))).toBe('OrderWrongStatus');
    expect(findOrder('o1').status).toBe('Paid');
  });

  it('pays back once what arrives after the order was canceled', async () => {
    asStripeOrder();
    await firstValueFrom(api.cancel('o1'));
    atStripe({ status: 'succeeded', tries: 1 });
    const order = await firstValueFrom(api.refreshPayment('o1'));
    expect(order).toMatchObject({ status: 'Canceled', refundedAmount: order.total });
    expect((await firstValueFrom(api.refreshPayment('o1'))).refunds).toHaveLength(1);
  });

  it('asks Stripe before it gives up an order whose time is over', async () => {
    asStripeOrder();
    atStripe({ status: 'succeeded', tries: 1 });
    changeOrder('o1', ['PendingPayment'], () => ({ reservedUntil: new Date(Date.now() - 1) }));
    expect(await firstValueFrom(api.order('o1'))).toMatchObject({
      status: 'PendingPayment',
      canPay: false,
    });
    expect((await firstValueFrom(api.refreshPayment('o1'))).status).toBe('Paid');
  });

  it('cancels an order whose time is over', async () => {
    changeOrder('o1', ['PendingPayment'], () => ({ reservedUntil: new Date(Date.now() - 1) }));
    expect((await firstValueFrom(api.order('o1'))).status).toBe('Canceled');
  });

  it('puts back into the basket what the shop still has', async () => {
    setBasketLines([]);
    const [{ productId }] = findOrder('o1').items;
    const before = goods.value;
    const withStock = (stock: number) =>
      (goods.value = before.map((good) => (good.id === productId ? { ...good, stock } : good)));
    withStock(0);
    await firstValueFrom(api.toBasket('o1'));
    expect(basketLines()).toEqual([]);
    withStock(5);
    await firstValueFrom(api.toBasket('o1'));
    expect(basketLines()).toEqual([{ productId, quantity: 1 }]);
    goods.value = before;
  });
});
