import { TestbedHarnessEnvironment } from '@angular/cdk/testing/testbed';
import { Component, inject, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { form } from '@angular/forms/signals';
import { MatFormFieldHarness } from '@angular/material/form-field/testing';
import { MatInputHarness } from '@angular/material/input/testing';
import { MoneyService } from '@services/money/money.service';
import { AppInfo } from '../../core/app-info';
import { amount, MoneyField } from './money-field';

@Component({
  imports: [MoneyField],
  template: `<app-money-field label="Refund" [field]="form.refund" />`,
})
class Page {
  private readonly money = inject(MoneyService);
  readonly model = signal({ refund: '' });
  readonly form = form(this.model, (path) =>
    amount(path.refund, this.money, { min: 1, max: 5000 }),
  );
}

it('says what is wrong with an amount', async () => {
  const shop = signal({ currency: 'usd', currencyDigits: 2 });
  TestBed.configureTestingModule({ providers: [{ provide: AppInfo, useValue: { shop } }] });
  const fixture = TestBed.createComponent(Page);
  const field = await TestbedHarnessEnvironment.loader(fixture).getHarness(MatFormFieldHarness);
  const input = (await field.getControl(MatInputHarness))!;
  expect(await field.getLabel()).toBe('Refund (USD)');

  const errorOf = async (text: string) => {
    await input.setValue(text);
    await input.blur();
    return (await field.getTextErrors())[0] ?? '';
  };
  expect(await errorOf('12,50')).toBe('Enter an amount like 1234.56.');
  expect(await errorOf('0')).toBe('Enter at least $0.01.');
  expect(await errorOf('50.01')).toBe('Enter at most $50.00.');
  expect(await errorOf('50')).toBe('');
});
