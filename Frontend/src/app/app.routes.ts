import { Route, Routes, UrlSegment } from '@angular/router';
import { links } from '@constants/links';
import { signedInGuard, startGuard } from './core/guards';
import { PageData } from './core/current-page';
import { signedOutRoutes } from './features/account/routes';
import { ServerErrorPage } from './features/errors/server-error-page';

/** Which page is at which address, and who may go there. The pages of a folder in `features/` are in its own routes.ts. */
export const routes: Routes = [
  {
    path: links.serverError.slice(1),
    title: 'Something went wrong',
    // Not loaded later and without a guard, because it must also work without a server.
    component: ServerErrorPage,
  },
  {
    path: '',
    loadComponent: () => import('./layout/account-layout').then((m) => m.AccountLayout),
    // Without this, the frame alone would answer for the start page.
    canMatch: [(_route: Route, segments: UrlSegment[]) => segments.length > 0],
    canActivate: [startGuard],
    children: signedOutRoutes,
  },
  {
    path: '',
    canActivate: [startGuard],
    loadComponent: () => import('./layout/shell').then((m) => m.Shell),
    children: [
      {
        path: '',
        pathMatch: 'full',
        title: 'Shop',
        loadComponent: () => import('@components/shop/shop.component').then((m) => m.ShopComponent),
      },
      {
        // The page sets the name of the product as its title.
        path: 'products/:id',
        data: { parents: [{ label: 'Shop', link: links.shop }] } satisfies PageData,
        loadComponent: () =>
          import('@components/shop/product/product.component').then((m) => m.ProductComponent),
      },
      { path: 'basket', loadChildren: () => import('./features/basket/routes') },
      {
        path: 'checkout',
        canActivate: [signedInGuard],
        data: { noSearch: true } satisfies PageData,
        loadChildren: () => import('./features/checkout/routes'),
      },
      {
        path: 'orders',
        canActivate: [signedInGuard],
        loadChildren: () => import('./features/orders/routes'),
      },
      {
        path: 'account',
        canActivate: [signedInGuard],
        loadChildren: () => import('./features/account/account-routes'),
      },
      {
        // Each page in it asks for its own permission.
        path: 'admin',
        canActivate: [signedInGuard],
        data: { admin: true, preload: false } satisfies PageData & { preload: boolean },
        loadChildren: () => import('./features/admin/routes'),
      },
      {
        path: links.forbidden.slice(1),
        title: 'No permission',
        loadComponent: () =>
          import('./features/errors/forbidden-page').then((m) => m.ForbiddenPage),
      },
      {
        // Every address that does not exist
        path: '**',
        title: 'Not found',
        loadComponent: () => import('./features/errors/not-found-page').then((m) => m.NotFoundPage),
      },
    ],
  },
];
