import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { MatSnackBar } from '@angular/material/snack-bar';
import { provideRouter } from '@angular/router';
import { Subject } from 'rxjs';
import { CatalogApi, ProductSummary } from '../../api/catalog-api';
import { AppInfo } from '../../core/app-info';
import { Basket } from '../../core/basket';
import { AppError } from '../../core/http/app-error';
import { registerIcons } from '../icons';
import { ProductCard } from './product-card';

const board: ProductSummary = {
  id: 'p1',
  name: 'Longridge 158',
  price: 42900,
  brand: 'Hollowpine',
  type: 'Boards',
  pictureId: 'x',
  availability: 'InStock',
};

describe('ProductCard', () => {
  let answers: Subject<unknown>[];
  const add = vi.fn(() => {
    const answer = new Subject();
    answers.push(answer);
    return answer;
  });

  function show(product: Partial<ProductSummary> = {}): HTMLElement {
    const shop = signal({ currency: 'usd', currencyDigits: 2 });
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        { provide: AppInfo, useValue: { shop } },
        { provide: Basket, useValue: { add } },
        {
          provide: CatalogApi,
          useValue: { pictureUrl: (id: string, size: number) => `/${id}/${size}` },
        },
      ],
    });
    TestBed.runInInjectionContext(registerIcons);
    const fixture = TestBed.createComponent(ProductCard);
    fixture.componentRef.setInput('product', { ...board, ...product });
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  }
  beforeEach(() => {
    answers = [];
    add.mockClear();
  });

  it('leads to the product and shows its price', () => {
    const element = show();
    expect(element.querySelector('a')?.getAttribute('href')).toBe('/products/p1');
    expect(element.textContent).toContain('$429.00');
    expect(element.querySelector('img')?.getAttribute('srcset')).toBe(
      '/x/320 320w, /x/800 800w, /x/1600 1600w',
    );
  });

  it('puts one into the basket, once for an impatient double click', () => {
    const button = show().querySelector('button');
    const open = vi.spyOn(TestBed.inject(MatSnackBar), 'open');
    button?.click();
    button?.click();
    expect(add).toHaveBeenCalledExactlyOnceWith('p1', 1);
    answers[0].next({});
    answers[0].complete();
    expect(open.mock.lastCall?.[0]).toBe('Longridge 158 is in your basket');
    button?.click();
    expect(add).toHaveBeenCalledTimes(2);
  });

  it('says why it could not be added', () => {
    const button = show().querySelector('button');
    const open = vi.spyOn(TestBed.inject(MatSnackBar), 'open');
    button?.click();
    answers[0].error(new AppError('conflict', 'Only 2 in stock.'));
    expect(open.mock.lastCall?.[0]).toBe('Only 2 in stock.');
  });

  it('has no button when the product is sold out', () => {
    const element = show({ availability: 'SoldOut' });
    expect(element.querySelector('button')).toBeNull();
    expect(element.textContent).toContain('Sold out');
  });

  it('draws a box for a product without a picture', () => {
    const element = show({ pictureId: null });
    expect(element.querySelector('img')).toBeNull();
    expect(element.querySelector('app-product-picture svg')).not.toBeNull();
  });
});
