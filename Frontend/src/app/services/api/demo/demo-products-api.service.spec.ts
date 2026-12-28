import { firstValueFrom } from 'rxjs';
import { ProductQuery } from '@services/api/products-api.service';
import { DemoProductsApiService } from './demo-products-api.service';
import { goods } from './data/goods';

describe('DemoProductsApiService', () => {
  const list = async (query: Partial<ProductQuery>) => {
    const all: ProductQuery = { orderBy: 'Name', ascending: true, page: 1, pageSize: 48 };
    const { items } = await firstValueFrom(new DemoProductsApiService().list({ ...all, ...query }));
    return items.map(({ name }) => name);
  };

  it('finds a part of the name in any case, and takes signs as they are', async () => {
    expect(await list({ search: 'GLOVE' })).toEqual(['Forester Glove', 'Pathfinder Glove']);
    expect(await list({ search: '%%' })).toEqual([]);
  });

  it('puts products of the same price in the order of their names, up and down', async () => {
    const same = ['Rime Liner', 'Two-Tone Pom'];
    expect((await list({ orderBy: 'Price' })).slice(1, 3)).toEqual(same);
    expect((await list({ orderBy: 'Price', ascending: false })).slice(-3, -1)).toEqual(same);
  });

  it('combines brand and type', async () => {
    expect(await list({ brandId: 'b1' })).toHaveLength(3);
    expect(await list({ brandId: 'b1', typeId: 't4' })).toEqual(['Cairn Beanie']);
  });

  it('shows no product that is switched off', async () => {
    const before = goods.value;
    goods.value = before.map((good) => ({ ...good, isActive: good.name !== 'Watch Cap' }));
    expect(await list({ typeId: 't4' })).not.toContain('Watch Cap');
    goods.value = before;
  });

  it('refuses what the server refuses', async () => {
    const refused = { code: 'InvalidInput' };
    await expect(list({ search: 'x' })).rejects.toMatchObject(refused);
    await expect(list({ search: 'x'.repeat(51) })).rejects.toMatchObject(refused);
    await expect(list({ pageSize: 49 })).rejects.toMatchObject(refused);
  });

  it('lists the brands and the types by name', async () => {
    const api = new DemoProductsApiService();
    for (const names of [await firstValueFrom(api.brands()), await firstValueFrom(api.types())]) {
      expect(names).toEqual([...names].sort((a, b) => (a.name < b.name ? -1 : 1)));
    }
  });
});
