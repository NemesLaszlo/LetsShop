import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import {
  Availability,
  CatalogApi,
  CatalogName,
  Product,
  ProductQuery,
  ProductSummary,
} from '../catalog-api';
import { Page } from '../page';
import { drawGear } from './drawings';
import { brands, Good, goods, lowStock, nameOf, types } from './goods';
import { answerData, pageOf, refusal, scenario } from './scenario';

function availability({ stock }: Good): Availability {
  if (stock === 0) return 'SoldOut';
  return stock <= lowStock ? 'LowStock' : 'InStock';
}

function summary(good: Good): ProductSummary {
  return {
    id: good.id,
    name: good.name,
    price: good.price,
    brand: nameOf(brands, good.brandId),
    type: nameOf(types, good.typeId),
    pictureId: good.pictureIds[0] ?? null,
    availability: availability(good),
  };
}

/** Also for the list of the administration, which asks for more. */
export function findGoods({ search, brandId, typeId, orderBy, ascending }: ProductQuery): Good[] {
  const text = search?.trim().toLowerCase() ?? '';
  const order = (a: Good, b: Good) =>
    orderBy === 'Price' ? a.price - b.price : a.name.localeCompare(b.name);
  return goods.value
    .filter(
      (good) =>
        good.name.toLowerCase().includes(text) &&
        (!brandId || good.brandId === brandId) &&
        (!typeId || good.typeId === typeId),
    )
    .sort((a, b) => (ascending ? order(a, b) : order(b, a)));
}

/** An uploaded picture has its address in place of an id. */
export function demoPicture(pictureId: string): string {
  if (pictureId.startsWith('data:')) return pictureId;
  const [productId, part] = pictureId.split('-');
  const good = goods.value.find(({ id }) => id === productId);
  return good ? drawGear(good.look, part === 'near') : '';
}

@Injectable()
export class DemoCatalogApi extends CatalogApi {
  products(query: ProductQuery): Observable<Page<ProductSummary>> {
    return answerData(() => {
      const active = findGoods(query).filter(({ isActive }) => isActive);
      return pageOf(active.map(summary), query.page, query.pageSize);
    });
  }

  product(id: string): Observable<Product> {
    return answerData(() => {
      const good = goods.value.find((one) => one.id === id && one.isActive);
      if (!good || scenario().empty) throw refusal(404, 'ProductNotFound');
      return {
        ...summary(good),
        description: good.description,
        pictureIds: good.pictureIds,
        stock: good.stock <= lowStock ? good.stock : null,
      };
    });
  }

  brands(): Observable<CatalogName[]> {
    return answerData(() => (scenario().empty ? [] : brands.value));
  }

  types(): Observable<CatalogName[]> {
    return answerData(() => (scenario().empty ? [] : types.value));
  }

  pictureUrl(pictureId: string): string {
    return demoPicture(pictureId);
  }
}
