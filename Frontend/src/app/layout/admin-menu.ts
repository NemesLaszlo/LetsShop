import { computed, inject, Injectable } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { forbiddenPage } from '../core/guards';
import { Session } from '../core/session';
import { adminNavigation } from './navigation';

/** The menu of the administration, with only the pages that the signed-in user may open. */
@Injectable({ providedIn: 'root' })
export class AdminMenu {
  private readonly session = inject(Session);

  readonly groups = computed(() =>
    adminNavigation
      .map(({ label, entries }) => ({
        label,
        entries: entries.filter(({ permission }) => this.session.has(permission)),
      }))
      .filter(({ entries }) => entries.length > 0),
  );
  /** The first page of the menu. Undefined for a customer. */
  readonly start = computed(() => this.groups().at(0)?.entries[0].link);
}

/** For `/admin`: who may not open the overview gets to the first page of their own menu. */
export const adminStartGuard: CanActivateFn = (_route, state) => {
  const router = inject(Router);
  const { start } = inject(AdminMenu);
  const first = start();
  if (!first) return forbiddenPage(router);
  return first === state.url.split(/[?#]/)[0] || router.createUrlTree([first]);
};
