import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { goods, lowStock } from '@services/api/demo/data/goods';
import { answerData, scenario } from '@services/api/demo/data/scenario';
import { OverviewApi, SellingRequirement, ShopOverview } from '../../admin/overview-api';
import { orders } from '../order-book';

@Injectable()
export class DemoOverviewApi extends OverviewApi {
  overview(): Observable<ShopOverview> {
    return answerData(() => {
      const { empty = false, payments = 'Demo' } = scenario();
      const all = orders();
      const beforeSelling: SellingRequirement[] = [
        { step: 'Payments', done: payments !== 'NotConfigured', required: true },
        { step: 'Products', done: !empty, required: true },
        { step: 'DeliveryMethods', done: !empty, required: true },
        { step: 'Mail', done: !empty, required: false },
        { step: 'Links', done: !empty, required: false },
      ];
      return {
        toShip: all.filter(({ status }) => status === 'Paid').length,
        waitingForPayment: all.filter(({ status }) => status === 'PendingPayment').length,
        lowStock: empty ? 0 : goods.value.filter(({ stock }) => stock <= lowStock).length,
        needAttention: all.filter(({ openAttention }) => openAttention.length > 0).length,
        openDisputes: all.flatMap(({ disputes }) => disputes).length,
        beforeSelling,
      };
    });
  }
}
