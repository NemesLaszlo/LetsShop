import { CatalogName, ProductQuery } from '../../api/catalog-api';
import { numberIn } from '../../core/number-in';
import { Choice } from '../../shared/form/select-field';

/** Fills the last row with two, three and four products next to each other. */
export const pageSize = 12;

export type Sort = 'name' | 'price' | 'price-down';

export const sorts: readonly Choice<Sort>[] = [
  { value: 'name', label: 'Name' },
  { value: 'price', label: 'Price, low to high' },
  { value: 'price-down', label: 'Price, high to low' },
];

/** What the list shows. A text is empty where nobody has chosen something. */
export interface ShopQuery {
  search: string;
  /** The ids of a brand and a type. */
  brand: string;
  type: string;
  sort: Sort;
  page: number;
}

/** What the address says, as text. */
export type QueryTexts = Partial<Record<keyof ShopQuery, string>>;

/** The names that can be chosen. */
export interface CatalogNames {
  brands: readonly CatalogName[];
  types: readonly CatalogName[];
}

/** The server refuses a shorter or a longer one. */
const shortestSearch = 2;
const longestSearch = 50;
/** Far beyond the last page of any shop, and still a number of products that the server can read. */
const lastPage = 100_000;

/** Reads the query from the address. Whatever makes no sense there is as if it were not there. */
export function readQuery(texts: QueryTexts): ShopQuery {
  const search = (texts.search ?? '').trim().slice(0, longestSearch).trim();
  return {
    search: search.length < shortestSearch ? '' : search,
    brand: texts.brand ?? '',
    type: texts.type ?? '',
    sort: sorts.find(({ value }) => value === texts.sort)?.value ?? 'name',
    page: numberIn(texts.page, 1, lastPage, 1),
  };
}

/** Leaves out a brand or a type that the shop does not have, for example one that was deleted after somebody saved the link. */
export function withKnownNames(query: ShopQuery, { brands, types }: CatalogNames): ShopQuery {
  const known = (names: readonly CatalogName[], id: string) =>
    names.some((name) => name.id === id) ? id : '';
  return { ...query, brand: known(brands, query.brand), type: known(types, query.type) };
}

/** A change for the address, which keeps the rest of it. Another choice starts on the first page. */
export function changeOf(change: Partial<Omit<ShopQuery, 'page'>>): Record<string, string | null> {
  const texts = Object.entries(change).map(([name, value]) => [
    name,
    // The usual order needs no place in the address.
    value === '' || value === 'name' ? null : value,
  ]);
  return { ...Object.fromEntries(texts), page: null };
}

/** Takes away everything that hides products. The order stays. */
export const withoutFilters = changeOf({ search: '', brand: '', type: '' });

export function isFiltered({ search, brand, type }: ShopQuery): boolean {
  return !!(search || brand || type);
}

export function toProductQuery({ search, brand, type, sort, page }: ShopQuery): ProductQuery {
  return {
    search: search || undefined,
    brandId: brand || undefined,
    typeId: type || undefined,
    orderBy: sort === 'name' ? 'Name' : 'Price',
    ascending: sort !== 'price-down',
    page,
    pageSize,
  };
}
