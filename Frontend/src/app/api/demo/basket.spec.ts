import { TestBed } from '@angular/core/testing';
import { firstValueFrom } from 'rxjs';
import { changeScenario } from '@services/api/demo/data/scenario';
import { basketLines, DemoBasketApi, setBasketLines } from './basket';

const fifty = Array.from({ length: 50 }, (_, index) => ({ productId: `x${index}`, quantity: 1 }));

describe('DemoBasketApi', () => {
  let api: DemoBasketApi;

  beforeEach(() => {
    changeScenario({ user: 'anna' });
    TestBed.configureTestingModule({ providers: [DemoBasketApi] });
    api = TestBed.inject(DemoBasketApi);
    setBasketLines([]);
  });

  it('sets the quantity, also of a product that is not in it yet', async () => {
    await firstValueFrom(api.setQuantity('p1', 2));
    await firstValueFrom(api.setQuantity('p1', 1));
    expect(basketLines()).toEqual([{ productId: 'p1', quantity: 1 }]);
  });

  it('removes with 0, also what is not sold any more', async () => {
    setBasketLines([{ productId: 'gone', quantity: 1 }]);
    expect((await firstValueFrom(api.setQuantity('gone', 0))).items).toEqual([]);
    expect(basketLines()).toEqual([]);
    await expect(firstValueFrom(api.setQuantity('gone', 1))).rejects.toMatchObject({
      code: 'ProductNotFound',
    });
  });

  it('has room for 50 products, and for more of one that is in it', async () => {
    setBasketLines([...fifty.slice(1), { productId: 'p1', quantity: 1 }]);
    await firstValueFrom(api.add('p1', 1));
    await expect(firstValueFrom(api.add('p4', 1))).rejects.toMatchObject({ code: 'BasketFull' });
    expect(basketLines()).toHaveLength(50);
  });

  it('takes over what a visitor chose, as far as there is room', () => {
    changeScenario({ user: undefined });
    setBasketLines([
      { productId: 'p1', quantity: 1 },
      { productId: 'p4', quantity: 1 },
    ]);
    const chosen = basketLines();
    changeScenario({ user: 'anna' });
    // Not `setBasketLines` after the login: the first look at the basket already moves what the visitor chose.
    expect(basketLines()).toEqual(chosen);
    setBasketLines(fifty.slice(1));
    changeScenario({ user: undefined });
    setBasketLines(chosen);
    changeScenario({ user: 'anna' });
    const ids = basketLines().map(({ productId }) => productId);
    expect(ids).toHaveLength(50);
    expect(ids).toContain('p1');
    expect(ids).not.toContain('p4');
  });
});
