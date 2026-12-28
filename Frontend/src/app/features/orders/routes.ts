import { Routes } from '@angular/router';
import { PageData } from '../../core/current-page';
import { links } from '../../core/links';
import { StubPage } from '../../shared/states/stub-page';

export default [
  {
    path: '',
    title: 'Orders',
    loadComponent: () => import('./orders-page').then((m) => m.OrdersPage),
  },
  {
    path: ':id',
    title: 'Order',
    component: StubPage,
    data: { parents: [{ label: 'Orders', link: links.orders }] } satisfies PageData,
  },
] satisfies Routes;
