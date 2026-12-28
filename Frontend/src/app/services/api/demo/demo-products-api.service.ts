import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { Page } from '@services/api/page';
import {
  Availability,
  CatalogName,
  Product,
  ProductQuery,
  ProductsApiService,
  ProductSummary,
} from '@services/api/products-api.service';
import { drawGear } from './data/drawings';
import { brands, byName, Good, goods, lowStock, nameOf, types } from './data/goods';
import { answerData, pageOf, refusal, scenario } from './data/scenario';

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

/**
 * Finds and orders like the server, and refuses what it refuses, so that no page works only with the demo data. Products of the
 * same price are in the order of their names. Also for the list of the administration, which asks for more.
 */
export function findGoods(query: ProductQuery): Good[] {
  const { search, brandId, typeId, orderBy, ascending, pageSize } = query;
  if ((search && (search.length < 2 || search.length > 50)) || pageSize > 48) {
    throw refusal(400, 'InvalidInput');
  }
  const text = search?.toLowerCase() ?? '';
  const direction = ascending ? 1 : -1;
  const order = (a: Good, b: Good) =>
    orderBy === 'Price'
      ? direction * (a.price - b.price) || byName(a, b)
      : direction * byName(a, b);
  return goods.value
    .filter(
      (good) =>
        good.name.toLowerCase().includes(text) &&
        (!brandId || good.brandId === brandId) &&
        (!typeId || good.typeId === typeId),
    )
    .sort(order);
}

/** An uploaded picture has its address in place of an id. */
export function demoPicture(pictureId: string): string {
  if (pictureId.startsWith('data:')) return pictureId;
  const [productId, part] = pictureId.split('-');
  const good = goods.value.find(({ id }) => id === productId);
  return good ? drawGear(good.look, part === 'near') : '';
}

/** The calls of `ProductsApiService`, answered from the memory of the page. */
@Injectable()
export class DemoProductsApiService implements Pick<ProductsApiService, keyof ProductsApiService> {
  list(query: ProductQuery): Observable<Page<ProductSummary>> {
    return answerData(() => {
      const active = findGoods(query).filter(({ isActive }) => isActive);
      return pageOf(active.map(summary), query.page, query.pageSize);
    });
  }

  get(id: string): Observable<Product> {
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
    return answerData(() => (scenario().empty ? [] : [...brands.value].sort(byName)));
  }

  types(): Observable<CatalogName[]> {
    return answerData(() => (scenario().empty ? [] : [...types.value].sort(byName)));
  }

  pictureUrl(pictureId: string): string {
    return demoPicture(pictureId);
  }
}
