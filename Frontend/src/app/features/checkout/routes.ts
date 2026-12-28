import { Routes } from '@angular/router';
import { StubPage } from '../../shared/states/stub-page';

export default [
  { path: '', title: 'Checkout', component: StubPage },
  {
    path: 'payment/:orderId',
    title: 'Payment',
    loadComponent: () => import('./payment-page').then((m) => m.PaymentPage),
  },
] satisfies Routes;
