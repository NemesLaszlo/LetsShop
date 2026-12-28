import { Observable } from 'rxjs';
import { Page } from './page';

export type Availability = 'InStock' | 'LowStock' | 'SoldOut';

/** A brand or a type of product. */
export interface CatalogName {
  id: string;
  name: string;
}

export interface ProductSummary {
  id: string;
  name: string;
  /** In the smallest unit of the currency, like every amount. */
  price: number;
  brand: string;
  type: string;
  /** The first picture. */
  pictureId: string | null;
  availability: Availability;
}

export interface Product extends ProductSummary {
  description: string;
  pictureIds: string[];
  /** Only when there are 5 or less. */
  stock: number | null;
}

export type ProductOrder = 'Name' | 'Price';

export interface ProductQuery {
  /** 2 to 50 characters. */
  search?: string;
  brandId?: string;
  typeId?: string;
  orderBy: ProductOrder;
  ascending: boolean;
  /** The first page is 1. */
  page: number;
  pageSize: number;
}

/** The widths in which the server keeps every picture. */
export const pictureSizes = [320, 800, 1600] as const;
export type PictureSize = (typeof pictureSizes)[number];

export abstract class CatalogApi {
  abstract products(query: ProductQuery): Observable<Page<ProductSummary>>;
  abstract product(id: string): Observable<Product>;
  abstract brands(): Observable<CatalogName[]>;
  abstract types(): Observable<CatalogName[]>;
  /** The address of a picture. `<app-product-picture>` shows it. */
  abstract pictureUrl(pictureId: string, size: PictureSize): string;
}
