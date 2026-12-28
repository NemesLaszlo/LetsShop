import { Provider } from '@angular/core';

/** The demo, with data in the memory of the page. The configuration `server` takes `environment.server.ts` in its place. */
export const environment = {
  /**
   * Loaded on its own before the start, so that the demo data does not count as a part of the application. When the file cannot be
   * loaded, the application starts without it: nothing answers then, and its error page offers to try again.
   */
  loadProviders: (): Promise<Provider[]> =>
    import('@services/api/demo/demo.providers').then(
      ({ demoProviders }) => demoProviders,
      () => [],
    ),
};
