import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Observable, of, Subject, throwError } from 'rxjs';
import { ErrorCode } from '../../api/error-code';
import { Order, OrdersApi } from '../../api/orders-api';
import { AppInfo } from '../../core/app-info';
import { AppError } from '../../core/http/app-error';
import { StripeLoader } from '../../core/stripe-loader';
import { registerIcons } from '../icons';
import { PaymentForm } from './payment-form';

const unpaid: Order = {
  id: 'o1',
  number: 100_027,
  createdAt: new Date(),
  status: 'PendingPayment',
  items: [],
  subtotal: 5000,
  deliveryPrice: 500,
  total: 5500,
  refundedAmount: 0,
  email: 'anna@example.com',
  address: {
    ...{ firstName: 'Anna', lastName: 'Example', line1: '12 Harbor Street', line2: null },
    ...{ city: 'Portland', state: null, postalCode: '04101', country: 'US' },
  },
  deliveryMethod: 'Standard',
  deliveryTime: '3 days',
  trackingNumber: null,
  reservedUntil: new Date(Date.now() + 60_000),
  canPay: true,
  canCancel: true,
  paymentError: null,
  refunds: [],
  isDemo: false,
};
const paidOrder: Order = { ...unpaid, status: 'Paid', canPay: false, reservedUntil: null };

describe('PaymentForm', () => {
  type Answer = Promise<{ error?: object; paymentIntent?: object }>;
  const confirmPayment = vi.fn<(options: object) => Answer>();
  const refreshPayment = vi.fn<(id: string) => Observable<Order>>();
  const startPayment = vi.fn<(id: string) => Observable<{ clientSecret: string }>>();
  const payDemo = vi.fn<(id: string, outcome: string) => Observable<Order>>();
  const order = vi.fn<(id: string) => Observable<Order>>();
  const create = vi.fn();
  const changed = vi.fn<(order: Order) => void>();
  let mode = 'Stripe';
  let fixture: ComponentFixture<PaymentForm>;

  async function show(change: Partial<Order> = {}, lastTry = 'none'): Promise<HTMLElement> {
    const element = { on: vi.fn(), mount: vi.fn(), destroy: vi.fn() };
    element.on.mockImplementation((event: string, run: () => void) => event === 'ready' && run());
    create.mockReturnValue(element);
    const stripe = { confirmPayment, elements: () => ({ create, update: vi.fn() }) };
    TestBed.configureTestingModule({
      providers: [
        {
          provide: OrdersApi,
          useValue: { refreshPayment, startPayment, payDemo, order },
        },
        { provide: StripeLoader, useValue: { load: () => Promise.resolve(stripe) } },
        {
          provide: AppInfo,
          useValue: {
            payments: () => ({ mode, isTest: false }),
            shop: () => ({ currency: 'usd', currencyDigits: 2 }),
          },
        },
      ],
    });
    TestBed.runInInjectionContext(registerIcons);
    fixture = TestBed.createComponent(PaymentForm);
    fixture.componentRef.setInput('order', { ...unpaid, ...change });
    fixture.componentRef.setInput('lastTry', lastTry);
    // As the pages do
    fixture.componentInstance.changed.subscribe((fresh) => {
      changed(fresh);
      fixture.componentRef.setInput('order', fresh);
    });
    await fixture.whenStable();
    return fixture.nativeElement as HTMLElement;
  }
  const button = (name: string) =>
    [...(fixture.nativeElement as HTMLElement).querySelectorAll('button')].find((one) =>
      one.textContent?.trim().startsWith(name),
    );
  const press = async (name: string) => {
    button(name)?.click();
    await fixture.whenStable();
  };
  const isHidden = (name: string) => !!button(name)?.closest('[hidden]');

  beforeEach(() => {
    vi.clearAllMocks();
    mode = 'Stripe';
    startPayment.mockReturnValue(of({ clientSecret: 'secret' }));
    refreshPayment.mockReturnValue(of(paidOrder));
    confirmPayment.mockResolvedValue({ paymentIntent: { status: 'succeeded' } });
  });

  it('gives Stripe what is known, and leads back to the order', async () => {
    await show();
    expect(create.mock.calls[0]).toMatchObject([
      'payment',
      {
        wallets: { link: 'never' },
        defaultValues: {
          billingDetails: {
            name: 'Anna Example',
            email: 'anna@example.com',
            address: { line1: '12 Harbor Street', postal_code: '04101', country: 'US' },
          },
        },
      },
    ]);
    await press('Pay $55.00');
    expect(confirmPayment.mock.calls[0][0]).toMatchObject({
      confirmParams: { return_url: `${location.origin}/orders/o1` },
      redirect: 'if_required',
    });
  });

  it('gives the order of the server to the page', async () => {
    await show();
    await press('Pay');
    expect(changed).toHaveBeenCalledExactlyOnceWith(paidOrder);
  });

  it('sends one payment for two clicks', async () => {
    let answer: (value: object) => void = () => undefined;
    confirmPayment.mockReturnValue(new Promise((done) => (answer = done)));
    await show();
    button('Pay')?.click();
    button('Pay')?.click();
    TestBed.tick();
    button('Pay')?.click();
    expect(confirmPayment).toHaveBeenCalledOnce();
    expect(fixture.componentInstance.busy()).toBe(true);
    answer({});
    await vi.waitUntil(() => changed.mock.calls.length > 0);
    expect(fixture.componentInstance.busy()).toBe(false);
  });

  it('says why it did not work, and lets somebody try again', async () => {
    confirmPayment.mockResolvedValue({ error: { type: 'card_error', message: 'Declined.' } });
    refreshPayment.mockReturnValue(of({ ...unpaid, paymentError: 'Declined.' }));
    const element = await show();
    await press('Pay');
    expect(element.querySelector('[role="alert"]')?.textContent).toContain('Declined.');
    expect(button('Pay')?.disabled).toBe(false);
  });

  it('leaves a wrong field to Stripe, without asking the server', async () => {
    confirmPayment.mockResolvedValue({ error: { type: 'validation_error', message: 'Empty.' } });
    await show();
    await press('Pay');
    expect(refreshPayment).not.toHaveBeenCalled();
    expect(button('Pay')?.disabled).toBe(false);
  });

  it.each<[string, () => Answer, string]>([
    ['Stripe took it', () => Promise.resolve({}), 'Your payment was sent'],
    [
      'its answer was lost',
      () => Promise.resolve({ error: { type: 'api_connection_error' } }),
      'We could not find out',
    ],
    ['it broke', () => Promise.reject(new Error('Broken')), 'We could not find out'],
  ])('offers no second payment when %s and the server is silent', async (_, answer, text) => {
    // The error is reported, which would end the test.
    vi.spyOn(console, 'error').mockImplementation(() => undefined);
    TestBed.configureTestingModule({ rethrowApplicationErrors: false });
    confirmPayment.mockImplementation(answer);
    refreshPayment.mockReturnValue(throwError(() => new AppError('offline')));
    const element = await show();
    await press('Pay');
    expect(element.textContent).toContain(text);
    expect(isHidden('Pay')).toBe(true);
    // The page must not offer to cancel the order now.
    expect(fixture.componentInstance.busy()).toBe(true);

    await press('Check again');
    expect(isHidden('Pay')).toBe(true);
    refreshPayment.mockReturnValue(of(unpaid));
    await press('Check again');
    expect(element.textContent).toContain('No payment arrived. You can try again.');
    expect(isHidden('Pay')).toBe(false);
    expect(fixture.componentInstance.busy()).toBe(false);
    expect(confirmPayment).toHaveBeenCalledOnce();
  });

  it('asks first when somebody comes back and nobody knows how it went', async () => {
    const element = await show({}, 'unknown');
    expect(element.textContent).toContain('We could not find out');
    expect(isHidden('Pay')).toBe(true);
  });

  it.each<ErrorCode>(['OrderWrongStatus', 'PaymentInProgress', 'AmountTooSmall'])(
    'loads the order again after %s',
    async (code) => {
      startPayment.mockReturnValue(throwError(() => new AppError('conflict', 'No.', { code })));
      order.mockReturnValue(of(paidOrder));
      await show();
      await vi.waitUntil(() => changed.mock.calls.length > 0);
      expect(changed).toHaveBeenCalledExactlyOnceWith(paidOrder);
      expect(create).not.toHaveBeenCalled();
    },
  );

  it.each<[string, Partial<Order>, string]>([
    ['NotConfigured', {}, 'Payments are not set up yet'],
    ['Demo', {}, 'other payment settings'],
    ['Stripe', { isDemo: true }, 'other payment settings'],
    ['Stripe', { canPay: false }, 'Your bank is still working'],
    ['Stripe', { canPay: false, reservedUntil: new Date(0) }, 'The time to pay is over'],
  ])('in the mode %s with %o it says why', async (now, change, text) => {
    mode = now;
    const element = await show(change);
    expect(element.textContent).toContain(text);
    expect(button('Pay')).toBeUndefined();
    expect(startPayment).not.toHaveBeenCalled();
  });

  it('simulates one payment at a time', async () => {
    mode = 'Demo';
    const answer = new Subject<Order>();
    payDemo.mockReturnValue(answer);
    await show({ isDemo: true });
    button('Pay')?.click();
    button('Decline')?.click();
    expect(payDemo).toHaveBeenCalledExactlyOnceWith('o1', 'Succeed');
    answer.next(paidOrder);
    answer.complete();
    await vi.waitUntil(() => changed.mock.calls.length > 0);
  });
});
