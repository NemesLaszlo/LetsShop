import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { Observable, of, Subject, throwError } from 'rxjs';
import { CatalogApi, CatalogName, ProductQuery } from '../../api/catalog-api';
import { AppInfo } from '../../core/app-info';
import { AppError } from '../../core/http/app-error';
import { registerIcons } from '../../shared/icons';
import { ShopPage } from './shop-page';

const hollowpine = { id: 'b1', name: 'Hollowpine' };

describe('ShopPage', () => {
  const products = vi.fn((query: ProductQuery) =>
    of({ items: [], page: query.page, pageSize: query.pageSize, total: 0 }),
  );
  const brands = vi.fn((): Observable<CatalogName[]> => of([hollowpine]));
  let harness: RouterTestingHarness;

  async function open(address: string) {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: '', component: ShopPage }], withComponentInputBinding()),
        { provide: AppInfo, useValue: { shop: signal({ currency: 'usd', currencyDigits: 2 }) } },
        { provide: CatalogApi, useValue: { products, brands, types: () => of([]) } },
      ],
    });
    TestBed.runInInjectionContext(registerIcons);
    harness = await RouterTestingHarness.create(address);
  }
  const text = () => harness.routeNativeElement?.textContent;

  beforeEach(() => {
    products.mockClear();
    brands.mockClear();
  });

  it('loads what the address says, once', async () => {
    await open('/?brand=b1&sort=price&page=3');
    await harness.fixture.whenStable();
    expect(products).toHaveBeenCalledExactlyOnceWith(
      expect.objectContaining({ brandId: 'b1', orderBy: 'Price', page: 3 }),
    );
  });

  it('waits for the names before it asks for a brand, and does not ask for one that is gone', async () => {
    const answer = new Subject<CatalogName[]>();
    brands.mockReturnValueOnce(answer);
    await open('/?brand=gone');
    expect(products).not.toHaveBeenCalled();
    answer.next([hollowpine]);
    answer.complete();
    await harness.fixture.whenStable();
    expect(products).toHaveBeenCalledExactlyOnceWith(
      expect.objectContaining({ brandId: undefined }),
    );
  });

  it('still shows products when the names cannot be loaded', async () => {
    brands.mockReturnValueOnce(throwError(() => new AppError('server')));
    await open('/?brand=b1');
    await harness.fixture.whenStable();
    expect(products).toHaveBeenCalledExactlyOnceWith(expect.objectContaining({ brandId: 'b1' }));
    expect(text()).toContain('The brands and types could not be loaded.');
  });

  it('tells an empty shop from a filter that finds nothing', async () => {
    await open('/');
    await harness.fixture.whenStable();
    expect(text()).toContain('The shop has no products yet');
    await TestBed.inject(Router).navigateByUrl('/?search=glove');
    await harness.fixture.whenStable();
    expect(text()).toContain('Nothing found');
  });
});
