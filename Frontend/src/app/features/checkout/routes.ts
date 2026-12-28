import { ActivatedRouteSnapshot, Routes } from '@angular/router';
import done from '@material-symbols/svg-400/outlined/check.svg';
import { links } from '@constants/links';
import { PageData } from '../../core/current-page';
import { provideIcons } from '../../shared/icons';
import { stepNames, steps } from './steps';

export default [
  {
    path: '',
    providers: [provideIcons({ done })],
    children: [
      { path: '', pathMatch: 'full', redirectTo: steps[0] },
      {
        path: 'payment/:orderId',
        title: stepNames.payment,
        loadComponent: () => import('./payment-page').then((m) => m.PaymentPage),
      },
      {
        // All steps are one page, which keeps what it has loaded.
        path: ':step',
        title: ({ params }: ActivatedRouteSnapshot) =>
          stepNames[params['step'] as keyof typeof stepNames] ?? 'Checkout',
        data: { parents: [{ label: 'Basket', link: links.basket }] } satisfies PageData,
        loadComponent: () => import('./checkout-page').then((m) => m.CheckoutPage),
      },
    ],
  },
] satisfies Routes;
