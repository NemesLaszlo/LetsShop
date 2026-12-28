import { inject } from '@angular/core';
import {
  CanActivateFn,
  CanDeactivateFn,
  NavigationError,
  RedirectCommand,
  Router,
  UrlTree,
} from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { links } from '@constants/links';
import { AccountApi, SignedInUser } from '../api/account-api';
import { AppInfo } from './app-info';
import { holds, Permission } from './permissions';
import { returnUrlOf } from './return-url';
import { Session } from './session';

/** The error page, without changing the address, so that a reload tries the same page again. */
function serverErrorPage(router: Router, url: string): RedirectCommand {
  return new RedirectCommand(
    router.createUrlTree([links.serverError], { queryParams: { returnUrl: url } }),
    { skipLocationChange: true },
  );
}

/** For a page whose code could not be loaded: no connection, or a new version replaced the files. */
export function showServerError(error: NavigationError): RedirectCommand {
  return serverErrorPage(inject(Router), error.url);
}

/** For the frame of all pages: it needs the currency and who is signed in. */
export const startGuard: CanActivateFn = async (_route, state) => {
  const router = inject(Router);
  try {
    await Promise.all([inject(AppInfo).load(), inject(Session).load()]);
    return true;
  } catch {
    return serverErrorPage(router, state.url);
  }
};

type Decision = (
  user: SignedInUser | null,
  router: Router,
  url: string,
) => boolean | UrlTree | RedirectCommand;

/** Waits for the user. When the server does not answer, the error page is shown and the address stays. */
function withUser(decide: Decision): CanActivateFn {
  return async (_route, state) => {
    const router = inject(Router);
    try {
      return decide(await inject(Session).load(), router, state.url);
    } catch {
      return serverErrorPage(router, state.url);
    }
  };
}

export const signedInGuard: CanActivateFn = withUser(
  (user, router, url) =>
    !!user || router.createUrlTree([links.login], { queryParams: { returnUrl: returnUrlOf(url) } }),
);

/** For the sign-in and the registration page. */
export const signedOutGuard: CanActivateFn = withUser(
  (user, router) => !user || router.createUrlTree([links.shop]),
);

/** Registration can be closed, and it is while there is no administrator yet. */
export const registrationGuard: CanActivateFn = async () => {
  const api = inject(AccountApi);
  const router = inject(Router);
  try {
    const { registrationOpen, setupNeeded } = await firstValueFrom(api.options());
    return (registrationOpen && !setupNeeded) || router.createUrlTree([links.login]);
  } catch {
    // The sign-in page asks for the same and shows what is wrong.
    return router.createUrlTree([links.login]);
  }
};

/** "You may not open this", without changing the address. */
export function forbiddenPage(router: Router): RedirectCommand {
  return new RedirectCommand(router.createUrlTree([links.forbidden]), { skipLocationChange: true });
}

/**
 * For a page that needs a permission: `canActivate: [needs('OrderReader')]`, after `signedInGuard`. The server checks it
 * again with every request; this only keeps people from pages that would stay empty.
 */
export function needs(permission: Permission): CanActivateFn {
  return withUser((user, router) => holds(user, permission) || forbiddenPage(router));
}

/** A page that may ask before it is left, for example because of unsaved changes. */
export interface CanLeave {
  canLeave(): boolean | Promise<boolean>;
}

export const canLeaveGuard: CanDeactivateFn<CanLeave> = (page) => page.canLeave();
