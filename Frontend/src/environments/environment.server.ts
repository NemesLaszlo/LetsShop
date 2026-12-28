import { Provider } from '@angular/core';

/** Asks the server. No demo class is named here, so the build has none of them. */
export const environment = {
  loadProviders: async (): Promise<Provider[]> => [],
};
