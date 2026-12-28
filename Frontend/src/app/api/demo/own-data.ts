import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { answerData, scenario } from '@services/api/demo/data/scenario';
import { Download, OwnDataApi } from '../own-data-api';
import { addresses } from './addresses';
import { basketLines } from './basket';
import { orders } from './order-book';
import { me } from './people';

@Injectable()
export class DemoOwnDataApi extends OwnDataApi {
  /** One JSON file, because a browser cannot write a ZIP file by itself. */
  download(): Observable<Download> {
    return answerData(() => {
      const user = me();
      const data = {
        profile: { userName: user?.userName, name: user?.displayName, email: user?.email },
        addresses: scenario().empty ? [] : addresses.value,
        basket: basketLines(),
        orders: orders()
          .filter(({ owner }) => owner === user?.userName)
          .map(({ number, createdAt, status, items, total }) => ({
            number,
            createdAt,
            status,
            items,
            total,
          })),
      };
      const content = new Blob([JSON.stringify(data, null, 2)], { type: 'application/json' });
      return { name: 'my-data.json', content };
    });
  }
}
