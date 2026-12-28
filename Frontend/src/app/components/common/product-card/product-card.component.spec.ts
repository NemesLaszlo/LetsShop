import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { MatSnackBar } from '@angular/material/snack-bar';
import { provideRouter } from '@angular/router';
import { EMPTY, Subject } from 'rxjs';
import { ProductsApiService, ProductSummary } from '@services/api/products-api.service';
import { BasketApi } from '../../../api/basket-api';
import { AppInfo } from '../../../core/app-info';
import { AppError } from '../../../core/http/app-error';
import { Session } from '../../../core/session';
import { registerIcons } from '../../../shared/icons';
import { ProductCardComponent } from './product-card.component';

const board: ProductSummary = {
  id: 'p1',
  name: 'Longridge 158',
  price: 42900,
  brand: 'Hollowpine',
  type: 'Boards',
  pictureId: 'x',
  availability: 'InStock',
};

describe('ProductCardComponent', () => {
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
        { provide: BasketApi, useValue: { content: () => EMPTY, add } },
        { provide: Session, useValue: { userId: signal(undefined) } },
        {
          provide: ProductsApiService,
          useValue: { pictureUrl: (id: string, size: number) => `/${id}/${size}` },
        },
      ],
    });
    TestBed.runInInjectionContext(registerIcons);
    const fixture = TestBed.createComponent(ProductCardComponent);
    fixture.componentRef.setInput('product', { ...board, ...product });
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  }
  /** The service of the basket goes on after its promises. */
  const settled = () => new Promise((resolve) => setTimeout(resolve));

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

  it('puts one into the basket, once for an impatient double click', async () => {
    const button = show().querySelector('button');
    const open = vi.spyOn(TestBed.inject(MatSnackBar), 'open');
    button?.click();
    button?.click();
    await settled();
    expect(add).toHaveBeenCalledExactlyOnceWith('p1', 1);
    answers[0].next({ items: [] });
    await settled();
    expect(open.mock.lastCall?.[0]).toBe('Longridge 158 is in your basket');
    button?.click();
    await settled();
    expect(add).toHaveBeenCalledTimes(2);
  });

  it('says why it could not be added', async () => {
    const button = show().querySelector('button');
    const open = vi.spyOn(TestBed.inject(MatSnackBar), 'open');
    button?.click();
    await settled();
    answers[0].error(new AppError('conflict', 'Only 2 in stock.'));
    await settled();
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
