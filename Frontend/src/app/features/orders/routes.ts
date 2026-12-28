import { Routes } from '@angular/router';
import { PageData } from '../../core/current-page';
import { links } from '../../core/links';

export default [
  {
    path: '',
    title: 'Orders',
    loadComponent: () => import('./orders-page').then((m) => m.OrdersPage),
  },
  {
    // The page adds the number of the order to its title.
    path: ':id',
    title: 'Order',
    data: { parents: [{ label: 'Orders', link: links.orders }] } satisfies PageData,
    loadComponent: () => import('./order-page').then((m) => m.OrderPage),
  },
] satisfies Routes;
