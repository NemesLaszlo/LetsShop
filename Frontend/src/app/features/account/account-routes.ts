import { Routes } from '@angular/router';

/** Below /account. */
export default [
  {
    path: '',
    title: 'Your account',
    loadComponent: () => import('./own-account-page').then((m) => m.OwnAccountPage),
  },
] satisfies Routes;
