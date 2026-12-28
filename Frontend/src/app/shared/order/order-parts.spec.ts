import { signal, Type } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { AppInfo } from '../../core/app-info';
import { OrderStatusText, orderStatusTexts } from './order-status';
import { OrderTotals } from './order-totals';

function show(component: Type<unknown>, inputs: Record<string, unknown>): HTMLElement {
  const shop = signal({ currency: 'usd', currencyDigits: 2 });
  TestBed.configureTestingModule({ providers: [{ provide: AppInfo, useValue: { shop } }] });
  const fixture = TestBed.createComponent(component);
  Object.entries(inputs).forEach(([name, value]) => fixture.componentRef.setInput(name, value));
  fixture.detectChanges();
  return fixture.nativeElement as HTMLElement;
}

describe('OrderTotals', () => {
  it.each<[Record<string, unknown>, string[]]>([
    [{ subtotal: 5000, delivery: null }, ['$50.00', 'Chosen at checkout', '$50.00']],
    [{ subtotal: 5000, delivery: 0 }, ['$50.00', 'Free', '$50.00']],
    [{ subtotal: 5000, delivery: 500 }, ['$50.00', '$5.00', '$55.00']],
    [
      { subtotal: 5000, delivery: 500, total: 5500, refunded: 1000 },
      ['$50.00', '$5.00', '$55.00', '$10.00'],
    ],
  ])('shows %o', (inputs, amounts) => {
    const element = show(OrderTotals, inputs);
    const texts = (name: string) =>
      [...element.querySelectorAll(name)].map((one) => one.textContent?.trim());
    expect(texts('dt')).toEqual(
      ['Products', 'Delivery', 'Total', 'Paid back'].slice(0, amounts.length),
    );
    expect(texts('dd')).toEqual(amounts);
  });
});

describe('OrderStatusText', () => {
  it('names the state', () => {
    expect(show(OrderStatusText, { status: 'PendingPayment' }).textContent).toBe(
      'Waiting for payment',
    );
    expect(Object.keys(orderStatusTexts)).toHaveLength(6);
  });
});
