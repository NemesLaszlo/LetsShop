import { Injectable } from '@angular/core';
import { from, Observable, switchMap } from 'rxjs';
import {
  brands,
  byName,
  Good,
  goods,
  lowStock,
  nameOf,
  types,
} from '@services/api/demo/data/goods';
import { answerData, pageOf, refusal, scenario } from '@services/api/demo/data/scenario';
import { findGoods } from '@services/api/demo/demo-products-api.service';
import { Page } from '@services/api/page';
import { CatalogName } from '@services/api/products-api.service';
import { newId } from '../../../core/new-id';
import {
  AdminCatalogApi,
  AdminProduct,
  AdminProductQuery,
  CatalogNameKind,
  NewProduct,
  ProductChange,
} from '../../admin/catalog-api';

const listOf = (kind: CatalogNameKind) => (kind === 'brands' ? brands : types);

function toProduct(good: Good): AdminProduct {
  const { id, name, description, price, stock, isActive, brandId, typeId, pictureIds } = good;
  return {
    id,
    name,
    description,
    price,
    stock,
    isActive,
    brand: { id: brandId, name: nameOf(brands, brandId) },
    type: { id: typeId, name: nameOf(types, typeId) },
    pictureIds,
  };
}

function find(id: string): Good {
  const good = goods.value.find((one) => one.id === id);
  if (!good) throw refusal(404, 'ProductNotFound');
  return good;
}

function change(id: string, update: (good: Good) => Partial<Good>): AdminProduct {
  const good = { ...find(id), ...update(find(id)) };
  goods.value = goods.value.map((one) => (one.id === id ? good : one));
  return toProduct(good);
}

function checkFree(kind: CatalogNameKind, name: string, id?: string): void {
  const isTaken = (one: CatalogName) =>
    one.id !== id && one.name.toLowerCase() === name.trim().toLowerCase();
  if (listOf(kind).value.some(isTaken)) throw refusal(409, 'NameTaken');
}

function toAddress(picture: Blob): Promise<string> {
  return new Promise((resolve, reject) => {
    const reader = new FileReader();
    reader.onload = () => resolve(reader.result as string);
    reader.onerror = () => reject(reader.error ?? new Error('The file cannot be read.'));
    reader.readAsDataURL(picture);
  });
}

@Injectable()
export class DemoAdminCatalogApi extends AdminCatalogApi {
  products(query: AdminProductQuery): Observable<Page<AdminProduct>> {
    return answerData(() => {
      const found = findGoods(query).filter(
        ({ isActive, stock }) =>
          (query.isActive === undefined || isActive === query.isActive) &&
          (!query.lowStock || stock <= lowStock),
      );
      return pageOf(found.map(toProduct), query.page, query.pageSize);
    });
  }

  product(id: string): Observable<AdminProduct> {
    return answerData(() => toProduct(find(id)));
  }

  create(product: NewProduct): Observable<AdminProduct> {
    return answerData(() => {
      const look = { drawing: 'boardHalf', main: '#8b8782', second: '#d9d3c5' } as const;
      const good: Good = { ...product, id: newId(), pictureIds: [], look };
      goods.value = [...goods.value, good];
      return toProduct(good);
    });
  }

  update(id: string, product: ProductChange): Observable<AdminProduct> {
    return answerData(() => change(id, () => product));
  }

  changeStock(id: string, by: number): Observable<AdminProduct> {
    return answerData(() =>
      change(id, ({ stock }) => {
        if (stock + by < 0) throw refusal(409, 'StockWouldBeNegative');
        return { stock: stock + by };
      }),
    );
  }

  addPicture(id: string, picture: Blob): Observable<AdminProduct> {
    return from(toAddress(picture)).pipe(
      switchMap((address) =>
        answerData(() =>
          change(id, ({ pictureIds }) => {
            if (pictureIds.length >= 8) throw refusal(409, 'PictureLimitReached');
            return { pictureIds: [...pictureIds, address] };
          }),
        ),
      ),
    );
  }

  orderPictures(id: string, pictureIds: string[]): Observable<AdminProduct> {
    return answerData(() => change(id, () => ({ pictureIds })));
  }

  deletePicture(id: string, pictureId: string): Observable<AdminProduct> {
    return answerData(() =>
      change(id, ({ pictureIds }) => ({
        pictureIds: pictureIds.filter((one) => one !== pictureId),
      })),
    );
  }

  names(kind: CatalogNameKind): Observable<CatalogName[]> {
    return answerData(() => (scenario().empty ? [] : [...listOf(kind).value].sort(byName)));
  }

  createName(kind: CatalogNameKind, name: string): Observable<CatalogName> {
    return answerData(() => {
      checkFree(kind, name);
      const created = { id: newId(), name: name.trim() };
      listOf(kind).value = [...listOf(kind).value, created];
      return created;
    });
  }

  rename(kind: CatalogNameKind, id: string, name: string): Observable<CatalogName> {
    return answerData(() => {
      checkFree(kind, name, id);
      const renamed = { id, name: name.trim() };
      listOf(kind).value = listOf(kind).value.map((one) => (one.id === id ? renamed : one));
      return renamed;
    });
  }

  deleteName(kind: CatalogNameKind, id: string): Observable<void> {
    return answerData(() => {
      if (goods.value.some(({ brandId, typeId }) => brandId === id || typeId === id)) {
        throw refusal(409, kind === 'brands' ? 'BrandInUse' : 'ProductTypeInUse');
      }
      listOf(kind).value = listOf(kind).value.filter((one) => one.id !== id);
    });
  }
}
