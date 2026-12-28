import { Injectable } from '@angular/core';
import { PreloadingStrategy, Route } from '@angular/router';
import { catchError, EMPTY, Observable } from 'rxjs';

/**
 * Loads the other pages in the background, so that a lost connection does not stop the navigation. Routes with
 * `data: { preload: false }` are left out: customers never need the pages of the administration.
 */
@Injectable({ providedIn: 'root' })
export class PreloadPages implements PreloadingStrategy {
  preload(route: Route, load: () => Observable<unknown>): Observable<unknown> {
    if (route.data?.['preload'] === false) return EMPTY;
    // It is loaded again when somebody opens the page, which then shows what is wrong.
    return load().pipe(catchError(() => EMPTY));
  }
}
