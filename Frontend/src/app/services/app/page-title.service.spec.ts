import { Component, inject } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Title } from '@angular/platform-browser';
import { provideRouter, TitleStrategy } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { AppApi } from '../../api/app-api';
import { PageTitleService } from './page-title.service';

@Component({ template: '' })
class ProductPage {
  constructor() {
    inject(PageTitleService).set('Snow boot');
  }
}
@Component({ template: '' })
class Page {}

it('keeps the title that a page set when only a tab in the address changes', async () => {
  TestBed.configureTestingModule({
    providers: [
      provideRouter([
        { path: 'basket', title: 'Basket', component: Page },
        { path: 'products/:id', component: ProductPage },
      ]),
      { provide: TitleStrategy, useExisting: PageTitleService },
      { provide: AppApi, useValue: {} },
    ],
  });
  const title = () => {
    TestBed.tick();
    return TestBed.inject(Title).getTitle();
  };
  const harness = await RouterTestingHarness.create('/basket');
  expect(title()).toBe('Basket · LetsShop');
  await harness.navigateByUrl('/products/p2');
  expect(title()).toBe('Snow boot · LetsShop');
  await harness.navigateByUrl('/products/p2?picture=2');
  expect(title()).toBe('Snow boot · LetsShop');
  await harness.navigateByUrl('/basket');
  expect(title()).toBe('Basket · LetsShop');
});
