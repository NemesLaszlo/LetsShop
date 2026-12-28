import {
  isFiltered,
  noFilters,
  readQuery,
  sameQuery,
  toProductQuery,
  toQueryParams,
  withKnownNames,
} from './shop-filter';

const nothingChosen = { search: '', brand: '', type: '', sort: 'name', page: 1 };

describe('shop filter', () => {
  it('reads the address', () => {
    const texts = { search: ' glove ', brand: 'b1', type: 't3', sort: 'price-down', page: '2' };
    expect(readQuery(texts)).toEqual({
      search: 'glove',
      brand: 'b1',
      type: 't3',
      sort: 'price-down',
      page: 2,
    });
  });

  it('takes nonsense in the address as nothing', () => {
    expect(readQuery({})).toEqual(nothingChosen);
    expect(readQuery({ search: ' a ', sort: 'color', page: '-1' })).toEqual(nothingChosen);
    expect(readQuery({ page: '99999999999' }).page).toBe(1);
  });

  it('cuts a search that is longer than the server allows', () => {
    expect(readQuery({ search: 'x'.repeat(200) }).search).toHaveLength(50);
  });

  it('leaves out a brand or a type that the shop does not have', () => {
    const names = { brands: [{ id: 'b1', name: 'Hollowpine' }], types: [] };
    const query = readQuery({ brand: 'b1', type: 'gone', sort: 'price' });
    expect(withKnownNames(query, names)).toEqual({ ...query, type: '' });
  });

  it('writes a change so that it starts on the first page and what is usual is left out', () => {
    expect(toQueryParams({ brand: 'b1' })).toEqual({ brand: 'b1', page: null });
    expect(toQueryParams({ brand: '', sort: 'name' })).toEqual({
      brand: null,
      sort: null,
      page: null,
    });
    expect(toQueryParams({ sort: 'price' })).toEqual({ sort: 'price', page: null });
  });

  it('keeps the order when the filters are taken away', () => {
    expect(toQueryParams(noFilters)).toEqual({ search: null, brand: null, type: null, page: null });
  });

  it('compares two queries by what they ask for', () => {
    const query = readQuery({ search: 'glove', brand: 'b1', type: 't1', sort: 'price', page: '2' });
    expect(sameQuery(query, { ...query })).toBe(true);
    for (const other of [
      { search: '' },
      { brand: '' },
      { type: '' },
      { sort: 'name' },
      { page: 1 },
    ]) {
      expect(sameQuery(query, { ...query, ...other } as typeof query)).toBe(false);
    }
  });

  it('knows whether something hides products', () => {
    expect(isFiltered(readQuery({ sort: 'price', page: '2' }))).toBe(false);
    expect(isFiltered(readQuery({ search: 'glove' }))).toBe(true);
    expect(isFiltered(readQuery({ type: 't1' }))).toBe(true);
  });

  it.each([
    [undefined, 'Name', true],
    ['price', 'Price', true],
    ['price-down', 'Price', false],
  ])('asks the server for the order "%s"', (sort, orderBy, ascending) => {
    expect(toProductQuery(readQuery({ sort, brand: 'b1' }))).toEqual({
      search: undefined,
      brandId: 'b1',
      typeId: undefined,
      orderBy,
      ascending,
      page: 1,
      pageSize: 12,
    });
  });
});
