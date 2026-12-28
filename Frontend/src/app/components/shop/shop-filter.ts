import { numberIn } from '@helpers/number-in';
import { CatalogName, ProductQuery } from '@services/api/products-api.service';

/** Fills the last row with two, three and four products next to each other. */
export const pageSize = 12;

export type Sort = 'name' | 'price' | 'price-down';

/** What the list shows. A text is empty where nobody has chosen something. */
export interface ShopQuery {
  search: string;
  /** The ids of a brand and a type. */
  brand: string;
  type: string;
  sort: Sort;
  page: number;
}

/** What somebody chose anew. An empty text takes the choice away. */
export type FilterChange = Partial<Omit<ShopQuery, 'page'>>;

/** One of several to choose from. */
export interface FilterChoice {
  value: string;
  label: string;
}

/** What the filters offer. */
export interface FilterChoices {
  brands: FilterChoice[];
  types: FilterChoice[];
}

export interface CatalogNames {
  brands: CatalogName[];
  types: CatalogName[];
}

export const sorts: { value: Sort; label: string }[] = [
  { value: 'name', label: 'Name' },
  { value: 'price', label: 'Price, low to high' },
  { value: 'price-down', label: 'Price, high to low' },
];

/** Takes away everything that hides products. The order stays. */
export const noFilters: FilterChange = { search: '', brand: '', type: '' };

/** The server refuses a shorter or a longer one. */
const shortestSearch = 2;
const longestSearch = 50;
/** Far beyond the last page of any shop, and still a number of products that the server can read. */
const lastPage = 100_000;

/** Until the names are there, that is only the choice that hides nothing. */
export function filterChoices(names: CatalogNames | undefined): FilterChoices {
  const toChoice = ({ id, name }: CatalogName): FilterChoice => ({ value: id, label: name });
  return {
    brands: [{ value: '', label: 'All brands' }, ...(names?.brands ?? []).map(toChoice)],
    types: [{ value: '', label: 'All types' }, ...(names?.types ?? []).map(toChoice)],
  };
}

/** Reads the query from the texts of the address. Whatever makes no sense there is as if it were not there. */
export function readQuery(address: Partial<Record<keyof ShopQuery, string>>): ShopQuery {
  const search = (address.search ?? '').trim().slice(0, longestSearch).trim();
  return {
    search: search.length < shortestSearch ? '' : search,
    brand: address.brand ?? '',
    type: address.type ?? '',
    sort: sorts.find(({ value }) => value === address.sort)?.value ?? 'name',
    page: numberIn(address.page, 1, lastPage, 1),
  };
}

/** Writes a change as query parameters for the address. Another choice starts on the first page. */
export function toQueryParams(change: FilterChange): Record<string, string | null> {
  const params: Record<string, string | null> = { page: null };
  for (const [part, value] of Object.entries(change)) {
    // The usual order needs no place in the address.
    params[part] = value === '' || value === 'name' ? null : value;
  }
  return params;
}

/** Leaves out a brand or a type that the shop does not have, for example one that was deleted after somebody saved the link. */
export function withKnownNames(query: ShopQuery, names: CatalogNames): ShopQuery {
  const isKnown = (list: CatalogName[], id: string) => list.some((name) => name.id === id);
  return {
    ...query,
    brand: isKnown(names.brands, query.brand) ? query.brand : '',
    type: isKnown(names.types, query.type) ? query.type : '',
  };
}

export function isFiltered({ search, brand, type }: ShopQuery): boolean {
  return !!(search || brand || type);
}

export function sameQuery(a: ShopQuery, b: ShopQuery): boolean {
  return (
    a.search === b.search &&
    a.brand === b.brand &&
    a.type === b.type &&
    a.sort === b.sort &&
    a.page === b.page
  );
}

/** What the server is asked for. */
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
