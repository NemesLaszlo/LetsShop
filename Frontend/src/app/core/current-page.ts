import { computed, inject, Injectable } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRouteSnapshot, NavigationEnd, Router } from '@angular/router';
import { filter, map, startWith } from 'rxjs';

/** A page above another one: `{ label: 'Orders', link: links.orders }`. */
export interface Parent {
  label: string;
  link: string;
}

/** What a route can say about its page in `data`. A child has what its parents say, unless it says something else. */
export interface PageData {
  /** For the breadcrumbs, from the top. */
  parents?: readonly Parent[];
  /** The pages of the administration have a menu of their own. */
  admin?: boolean;
  /** Without the search for products, for example in the checkout, where it would only lead away. */
  noSearch?: boolean;
}

/** Where the application is at the moment, for the frame around the pages. */
@Injectable({ providedIn: 'root' })
export class CurrentPage {
  private readonly router = inject(Router);
  private readonly now = toSignal(
    this.router.events.pipe(
      filter((event) => event instanceof NavigationEnd),
      startWith(null),
      map(() => ({ url: this.router.url, data: this.readData() })),
    ),
    { requireSync: true },
  );

  readonly url = computed(() => this.now().url);
  readonly data = computed(() => this.now().data);

  private readData(): PageData {
    const data: PageData = {};
    let route: ActivatedRouteSnapshot | null = this.router.routerState.snapshot.root;
    while (route) {
      Object.assign(data, route.data);
      route = route.firstChild;
    }
    return data;
  }
}
