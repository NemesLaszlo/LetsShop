import { inject, Injectable } from '@angular/core';
import { map, Observable } from 'rxjs';
import { ApiService } from '@services/api/api.service';
import { toPage } from '@services/api/convert';
import {
  adminBrandsCreateRequest,
  adminBrandsDeleteRequest,
  adminBrandsListRequest,
  adminBrandsRenameRequest,
  adminPicturesDeleteRequest,
  adminProductsAddPictureRequest,
  adminProductsChangeRequest,
  adminProductsChangeStockRequest,
  adminProductsCreateRequest,
  adminProductsGetRequest,
  adminProductsOrderPicturesRequest,
  adminProductsSearchRequest,
  adminProductTypesCreateRequest,
  adminProductTypesDeleteRequest,
  adminProductTypesListRequest,
  adminProductTypesRenameRequest,
} from '@services/api/generated/@angular/common.gen';
import { formDataBodySerializer } from '@services/api/generated/client';
import { Page } from '@services/api/page';
import { CatalogName, toRequestQuery } from '@services/api/products-api.service';
import {
  AdminCatalogApi,
  AdminProduct,
  AdminProductQuery,
  CatalogNameKind,
  NewProduct,
  ProductChange,
} from '../../admin/catalog-api';

/** Brands and types have the same four requests. */
const nameRequests = {
  brands: {
    list: adminBrandsListRequest,
    create: adminBrandsCreateRequest,
    rename: adminBrandsRenameRequest,
    delete: adminBrandsDeleteRequest,
  },
  'product-types': {
    list: adminProductTypesListRequest,
    create: adminProductTypesCreateRequest,
    rename: adminProductTypesRenameRequest,
    delete: adminProductTypesDeleteRequest,
  },
};

@Injectable()
export class ServerAdminCatalogApi extends AdminCatalogApi {
  private readonly server = inject(ApiService);

  products(query: AdminProductQuery): Observable<Page<AdminProduct>> {
    const { isActive: IsActive, lowStock: LowStock } = query;
    return this.server
      .send(adminProductsSearchRequest({ query: { ...toRequestQuery(query), IsActive, LowStock } }))
      .pipe(map((answer) => toPage(answer, query, (product) => product)));
  }

  product(id: string): Observable<AdminProduct> {
    return this.server.send(adminProductsGetRequest({ path: { id } }));
  }

  create(product: NewProduct): Observable<AdminProduct> {
    return this.server.send(adminProductsCreateRequest({ body: product }));
  }

  update(id: string, product: ProductChange): Observable<AdminProduct> {
    return this.server.send(adminProductsChangeRequest({ path: { id }, body: product }));
  }

  changeStock(id: string, change: number, note: string): Observable<AdminProduct> {
    const body = { change, note };
    return this.server.send(adminProductsChangeStockRequest({ path: { id }, body }));
  }

  addPicture(id: string, picture: Blob): Observable<AdminProduct> {
    const request = adminProductsAddPictureRequest({
      path: { id },
      body: { picture },
      // The generated function would send JSON. Without the header, the browser writes the one that a form needs.
      ...formDataBodySerializer,
      headers: { 'Content-Type': null },
    });
    return this.server.send(request);
  }

  orderPictures(id: string, pictureIds: string[]): Observable<AdminProduct> {
    const body = { pictureIds };
    return this.server.send(adminProductsOrderPicturesRequest({ path: { id }, body }));
  }

  deletePicture(_id: string, pictureId: string): Observable<AdminProduct> {
    return this.server.send(adminPicturesDeleteRequest({ path: { id: pictureId } }));
  }

  names(kind: CatalogNameKind): Observable<CatalogName[]> {
    return this.server.send(nameRequests[kind].list());
  }

  createName(kind: CatalogNameKind, name: string): Observable<CatalogName> {
    return this.server.send(nameRequests[kind].create({ body: { name } }));
  }

  rename(kind: CatalogNameKind, id: string, name: string): Observable<CatalogName> {
    return this.server.send(nameRequests[kind].rename({ path: { id }, body: { name } }));
  }

  deleteName(kind: CatalogNameKind, id: string): Observable<void> {
    return this.server.done(nameRequests[kind].delete({ path: { id } }));
  }
}
