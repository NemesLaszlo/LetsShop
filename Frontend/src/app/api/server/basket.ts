import { inject, Injectable } from '@angular/core';
import { map, Observable } from 'rxjs';
import { ApiService } from '@services/api/api.service';
import { BasketDto } from '@services/api/generated';
import {
  basketAddItemRequest,
  basketChangeItemRequest,
  basketClearRequest,
  basketGetRequest,
  basketRemoveItemRequest,
} from '@services/api/generated/@angular/common.gen';
import { BasketApi, BasketContent } from '../basket-api';

function toContent({ items, subtotal }: BasketDto): BasketContent {
  return {
    items: items.map((item) => ({
      ...item,
      pictureId: item.pictureId ?? null,
      problem: item.problem ?? null,
    })),
    subtotal,
  };
}

@Injectable()
export class ServerBasketApi extends BasketApi {
  private readonly server = inject(ApiService);

  content(): Observable<BasketContent> {
    return this.server.send(basketGetRequest()).pipe(map(toContent));
  }

  add(productId: string, quantity: number): Observable<BasketContent> {
    const body = { productId, quantity };
    return this.server.send(basketAddItemRequest({ body })).pipe(map(toContent));
  }

  setQuantity(productId: string, quantity: number): Observable<BasketContent> {
    const request = basketChangeItemRequest({ path: { productId }, body: { quantity } });
    return this.server.send(request).pipe(map(toContent));
  }

  remove(productId: string): Observable<BasketContent> {
    return this.server.send(basketRemoveItemRequest({ path: { productId } })).pipe(map(toContent));
  }

  clear(): Observable<BasketContent> {
    return this.server.send(basketClearRequest()).pipe(map(toContent));
  }
}
