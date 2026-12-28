import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { Observable, of, Subject, throwError } from 'rxjs';
import { CatalogName, ProductQuery, ProductsApiService } from '@services/api/products-api.service';
import { AppInfo } from '../../core/app-info';
import { AppError } from '../../core/http/app-error';
import { registerIcons } from '../../shared/icons';
import { ShopComponent } from './shop.component';

const hollowpine = { id: 'b1', name: 'Hollowpine' };

describe('ShopComponent', () => {
  const products = vi.fn((query: ProductQuery) =>
    of({ items: [], page: query.page, pageSize: query.pageSize, total: 0 }),
  );
  const brands = vi.fn((): Observable<CatalogName[]> => of([hollowpine]));
  let harness: RouterTestingHarness;

  async function open(address: string) {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: '', component: ShopComponent }], withComponentInputBinding()),
        { provide: AppInfo, useValue: { shop: signal({ currency: 'usd', currencyDigits: 2 }) } },
        { provide: ProductsApiService, useValue: { list: products, brands, types: () => of([]) } },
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

  it('does not load the products again when the names change nothing', async () => {
    const answer = new Subject<CatalogName[]>();
    brands.mockReturnValueOnce(answer);
    await open('/?sort=price');
    TestBed.tick();
    expect(products).toHaveBeenCalledOnce();
    answer.next([hollowpine]);
    answer.complete();
    await harness.fixture.whenStable();
    expect(products).toHaveBeenCalledOnce();
  });

  it('still shows products when the names cannot be loaded', async () => {
    brands.mockReturnValueOnce(throwError(() => new AppError('server')));
    await open('/?brand=b1');
    await harness.fixture.whenStable();
    expect(products).toHaveBeenCalledExactlyOnceWith(expect.objectContaining({ brandId: 'b1' }));
    expect(text()).toContain('The brands and types could not be loaded.');
  });

  it.each([
    [1, 18, 'Showing 1 to 12 of 18'],
    [2, 18, 'Showing 13 to 18 of 18'],
    [2, 24, 'Showing 13 to 24 of 24'],
    [1, 12, '12 results'],
    [1, 1, '1 result'],
    [1, 0, ''],
    [3, 18, '18 results'],
  ])('says which products are on page %i of %i', async (page, total, expected) => {
    // The paginator leads away from a page past the end. The answer for that page is on the screen until then.
    products.mockImplementationOnce((query) =>
      of({ items: [], page: query.page, pageSize: query.pageSize, total }),
    );
    await open(`/?page=${page}`);
    const shown = harness.routeNativeElement?.querySelector('.page-head [role="status"]');
    expect(shown?.textContent).toBe(expected);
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
