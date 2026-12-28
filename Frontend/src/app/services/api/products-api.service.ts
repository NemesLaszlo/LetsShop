import { inject, Injectable } from '@angular/core';
import { map, Observable } from 'rxjs';
import { ApiService } from './api.service';
import { part, toPage } from './convert';
import { ProductListItemDto } from './generated';
import {
  brandsListRequest,
  productsGetRequest,
  productsSearchRequest,
  productTypesListRequest,
} from './generated/@angular/common.gen';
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

/** The products as customers see them, with the brands and types to filter them by. */
@Injectable({ providedIn: 'root' })
export class ProductsApiService {
  private readonly apiService = inject(ApiService);

  list(query: ProductQuery): Observable<Page<ProductSummary>> {
    return this.apiService
      .send(productsSearchRequest({ query: toRequestQuery(query) }))
      .pipe(map((answer) => toPage(answer, query, toSummary)));
  }

  get(id: string): Observable<Product> {
    return this.apiService
      .send(productsGetRequest({ path: { id } }))
      .pipe(map((dto) => ({ ...dto, ...toSummary(dto), stock: dto.stock ?? null })));
  }

  brands(): Observable<CatalogName[]> {
    return this.apiService.send(brandsListRequest());
  }

  types(): Observable<CatalogName[]> {
    return this.apiService.send(productTypesListRequest());
  }

  /** The address of a picture. It is not in the generated client, because the browser asks for it and not the application. */
  pictureUrl(pictureId: string, size: PictureSize): string {
    return `/api/pictures/${encodeURIComponent(pictureId)}/${size}`;
  }
}

/** Also for the list of the administration. */
export function toRequestQuery(query: ProductQuery) {
  return {
    Search: query.search,
    BrandId: query.brandId,
    TypeId: query.typeId,
    OrderBy: query.orderBy,
    OrderByAsc: query.ascending,
    ...part(query),
  };
}

function toSummary(dto: ProductListItemDto): ProductSummary {
  return { ...dto, pictureId: dto.pictureId ?? null };
}
