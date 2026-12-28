import { Routes } from '@angular/router';
import { registrationGuard, signedOutGuard } from '../../core/guards';
import { StubPage } from '../../shared/states/stub-page';

// This list is part of the first download, because the router needs it to decide where an address belongs. The pages
// themselves are loaded when they are opened.

/** The pages in the narrow frame. Those that a mail links to also open for somebody who is signed in. */
export const signedOutRoutes: Routes = [
  {
    path: 'login',
    title: 'Sign in',
    canActivate: [signedOutGuard],
    loadComponent: () => import('./sign-in-page').then((m) => m.SignInPage),
  },
  {
    path: 'register',
    title: 'Create an account',
    canActivate: [signedOutGuard, registrationGuard],
    loadComponent: () => import('./register-page').then((m) => m.RegisterPage),
  },
  { path: 'forgot-password', title: 'Forgot your password?', component: StubPage },
  { path: 'reset-password', title: 'Choose a new password', component: StubPage },
  { path: 'confirm-email', title: 'Confirm your email', component: StubPage },
];
