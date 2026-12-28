import { Routes } from '@angular/router';
import { PageData } from '../../../core/current-page';
import { needs } from '../../../core/guards';
import { links } from '../../../core/links';
import { StubPage } from '../../../shared/states/stub-page';

// To change an order needs OrderAdmin: show those buttons only with `session.has('OrderAdmin')`.
const canActivate = [needs('OrderReader')];

export default [
  { path: 'orders', title: 'Orders', canActivate, component: StubPage },
  {
    path: 'orders/:id',
    title: 'Order',
    canActivate,
    component: StubPage,
    data: { parents: [{ label: 'Orders', link: links.adminOrders }] } satisfies PageData,
  },
] satisfies Routes;
