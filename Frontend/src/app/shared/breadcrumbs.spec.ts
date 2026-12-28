import { Component, inject } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, TitleStrategy } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { AppApi } from '../api/app-api';
import { PageTitle } from '../core/page-title';
import { Breadcrumbs } from './breadcrumbs';
import { registerIcons } from './icons';

@Component({ imports: [Breadcrumbs], template: '<app-breadcrumbs />' })
class OrderPage {
  constructor() {
    inject(PageTitle).set('Order 7');
  }
}
@Component({ imports: [Breadcrumbs], template: '<app-breadcrumbs />' })
class Page {}

it('leads back to the pages above', async () => {
  TestBed.configureTestingModule({
    providers: [
      provideRouter([
        { path: 'orders', title: 'Orders', component: Page },
        {
          path: 'orders/:id',
          component: OrderPage,
          data: { parents: [{ label: 'Orders', link: '/orders' }] },
        },
      ]),
      { provide: TitleStrategy, useExisting: PageTitle },
      { provide: AppApi, useValue: {} },
    ],
  });
  TestBed.runInInjectionContext(registerIcons);
  const harness = await RouterTestingHarness.create('/orders');
  const nav = () => harness.routeNativeElement?.querySelector('nav');
  expect(nav()).toBeNull();

  await harness.navigateByUrl('/orders/7');
  await harness.fixture.whenStable();
  expect(nav()?.querySelector('a')?.getAttribute('href')).toBe('/orders');
  expect(nav()?.querySelector('[aria-current="page"]')?.textContent).toBe('Order 7');
});
