import { Routes } from '@angular/router';
import { PageData } from '../../core/current-page';
import { links } from '../../core/links';

// This list is part of the first download, because the shop is the start page. The pages are loaded when they are opened.
export const shopRoutes: Routes = [
  {
    path: '',
    pathMatch: 'full',
    title: 'Shop',
    loadComponent: () => import('./shop-page').then((m) => m.ShopPage),
  },
  {
    // The page sets the name of the product as its title.
    path: 'products/:id',
    data: { parents: [{ label: 'Shop', link: links.shop }] } satisfies PageData,
    loadComponent: () => import('./product-page').then((m) => m.ProductPage),
  },
];
