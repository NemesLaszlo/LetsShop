import { Observable } from 'rxjs';
import { Page } from '@services/api/page';
import { CatalogName, ProductQuery } from '@services/api/products-api.service';

export interface AdminProduct {
  id: string;
  name: string;
  description: string;
  price: number;
  stock: number;
  /** Customers see only active products. */
  isActive: boolean;
  brand: CatalogName;
  type: CatalogName;
  /** In the order in which the page of the product shows them. */
  pictureIds: string[];
}

export interface AdminProductQuery extends ProductQuery {
  isActive?: boolean;
  lowStock?: boolean;
}

export interface ProductChange {
  name: string;
  description: string;
  price: number;
  brandId: string;
  typeId: string;
  isActive: boolean;
}

export interface NewProduct extends ProductChange {
  stock: number;
}

export type CatalogNameKind = 'brands' | 'product-types';

/** Products, brands and types for the administration. */
export abstract class AdminCatalogApi {
  abstract products(query: AdminProductQuery): Observable<Page<AdminProduct>>;
  abstract product(id: string): Observable<AdminProduct>;
  abstract create(product: NewProduct): Observable<AdminProduct>;
  abstract update(id: string, product: ProductChange): Observable<AdminProduct>;
  /** Adds or takes away. The new number is never sent, because somebody may buy at the same moment. */
  abstract changeStock(id: string, change: number, note: string): Observable<AdminProduct>;
  abstract addPicture(id: string, picture: Blob): Observable<AdminProduct>;
  abstract orderPictures(id: string, pictureIds: string[]): Observable<AdminProduct>;
  abstract deletePicture(id: string, pictureId: string): Observable<AdminProduct>;

  abstract names(kind: CatalogNameKind): Observable<CatalogName[]>;
  abstract createName(kind: CatalogNameKind, name: string): Observable<CatalogName>;
  abstract rename(kind: CatalogNameKind, id: string, name: string): Observable<CatalogName>;
  /** Refused while a product uses it. */
  abstract deleteName(kind: CatalogNameKind, id: string): Observable<void>;
}
