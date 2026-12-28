import { inject, Injectable } from '@angular/core';
import { map, Observable } from 'rxjs';
import {
  CatalogApi,
  CatalogName,
  PictureSize,
  Product,
  ProductQuery,
  ProductSummary,
} from '../catalog-api';
import { ProductListItemDto } from '../generated';
import {
  brandsListRequest,
  productsGetRequest,
  productsSearchRequest,
  productTypesListRequest,
} from '../generated/@angular/common.gen';
import { Page } from '../page';
import { part, toPage } from './convert';
import { Server } from './server';

/** Also for the list of the administration. */
export function productQuery(query: ProductQuery) {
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

@Injectable()
export class ServerCatalogApi extends CatalogApi {
  private readonly server = inject(Server);

  products(query: ProductQuery): Observable<Page<ProductSummary>> {
    return this.server
      .send(productsSearchRequest({ query: productQuery(query) }))
      .pipe(map((answer) => toPage(answer, query, toSummary)));
  }

  product(id: string): Observable<Product> {
    return this.server
      .send(productsGetRequest({ path: { id } }))
      .pipe(map((dto) => ({ ...dto, ...toSummary(dto), stock: dto.stock ?? null })));
  }

  brands(): Observable<CatalogName[]> {
    return this.server.send(brandsListRequest());
  }

  types(): Observable<CatalogName[]> {
    return this.server.send(productTypesListRequest());
  }

  /** Not in the generated client, because a browser and not the application asks for a picture. */
  pictureUrl(pictureId: string, size: PictureSize): string {
    return `/api/pictures/${encodeURIComponent(pictureId)}/${size}`;
  }
}
