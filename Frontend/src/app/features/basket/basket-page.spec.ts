import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { ProductsApiService } from '@services/api/products-api.service';
import { BasketService } from '@services/basket/basket.service';
import { ToastService } from '@services/toast/toast.service';
import { BasketContent, BasketItem } from '../../api/basket-api';
import { AppInfo } from '../../core/app-info';
import { AppError } from '../../core/http/app-error';
import { registerIcons } from '../../shared/icons';
import { BasketPage } from './basket-page';

const cap: BasketItem = {
  productId: 'p1',
  name: 'Watch Cap',
  unitPrice: 2400,
  pictureId: null,
  quantity: 5,
  lineTotal: 12_000,
  available: 60,
  problem: null,
};

describe('BasketPage', () => {
  const content = signal<BasketContent | undefined>(undefined);
  const setQuantity = vi.fn(() => of({}));
  const failed = vi.fn();
  let element: HTMLElement;

  async function show(...items: Partial<BasketItem>[]) {
    content.set({ items: items.map((item) => ({ ...cap, ...item })), subtotal: 12_000 });
    const shop = signal({ currency: 'usd', currencyDigits: 2 });
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        { provide: AppInfo, useValue: { shop } },
        { provide: BasketService, useValue: { content, setQuantity, load: () => of(content()) } },
        { provide: ProductsApiService, useValue: {} },
        { provide: ToastService, useValue: { failed } },
      ],
    });
    TestBed.runInInjectionContext(registerIcons);
    const fixture = TestBed.createComponent(BasketPage);
    await fixture.whenStable();
    element = fixture.nativeElement as HTMLElement;
  }
  const button = (name: string) => element.querySelector<HTMLElement>(`[aria-label="${name}"]`);
  const wayOn = () => element.querySelector('section a')?.getAttribute('href');

  beforeEach(() => {
    setQuantity.mockClear();
    failed.mockClear();
  });

  it('leads to the checkout', async () => {
    await show({});
    expect(wayOn()).toBe('/checkout');
    expect(element.querySelector('.problem')).toBeNull();
  });

  it('says what is wrong with a product, and does not lead on before that is changed', async () => {
    await show(
      { problem: 'LessInStock', available: 3 },
      { productId: 'p2', name: 'Gone', problem: 'Unavailable' },
      { productId: 'p3', name: 'Rime Liner', problem: 'LessInStock', available: 0 },
    );
    const problems = [...element.querySelectorAll('li .problem')].map((one) => one.textContent);
    expect(problems).toEqual(['Only 3 in stock', 'Not sold any more', 'Sold out']);
    expect(wayOn()).toBeUndefined();
    expect(element.querySelector('section button')?.getAttribute('aria-disabled')).toBe('true');
  });

  it('goes down to what is in stock with one press', async () => {
    await show({ problem: 'LessInStock', available: 3 });
    button('Fewer of Watch Cap')?.click();
    expect(setQuantity).toHaveBeenCalledExactlyOnceWith('p1', 3);
  });

  it('only offers to remove what cannot be bought at all', async () => {
    await show({ problem: 'Unavailable' });
    expect(button('Fewer of Watch Cap')).toBeNull();
    expect(button('Remove Watch Cap')).not.toBeNull();
  });

  it('says why the server refused a change', async () => {
    const error = new AppError('conflict');
    setQuantity.mockReturnValueOnce(throwError(() => error));
    await show({});
    button('More of Watch Cap')?.click();
    expect(failed).toHaveBeenCalledExactlyOnceWith(error);
  });
});
