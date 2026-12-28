import { computed, inject, Injectable, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { AppApi, AppDetails } from '../api/app-api';

/** Until the server has answered. Only the page "Something went wrong" is ever shown with it. */
const asShipped: AppDetails = {
  name: 'LetsShop',
  logo: null,
  version: '',
  demo: false,
  shop: {
    currency: 'usd',
    currencyDigits: 2,
    countries: [],
    reservationMinutes: 30,
    links: { contact: null, terms: null, privacy: null, returns: null },
  },
  payments: { mode: 'NotConfigured', publishableKey: null, isTest: null },
  pictures: { maxUploadBytes: 0, maxPictures: 0 },
  mail: false,
};

/**
 * What the server says about the shop. Titles, texts and the bar read the name and the logo here, because administrators can
 * change them. It is loaded before the first page (`startGuard`), because no price can be shown without the currency.
 */
@Injectable({ providedIn: 'root' })
export class AppInfo {
  private readonly api = inject(AppApi);
  private readonly details = signal(asShipped);
  private loading: Promise<void> | null = null;

  readonly name = computed(() => this.details().name);
  /** The address of the picture next to the name. */
  readonly logo = computed(() => this.details().logo ?? 'favicon.svg');
  readonly demo = computed(() => this.details().demo);
  readonly shop = computed(() => this.details().shop);
  readonly payments = computed(() => this.details().payments);
  readonly pictures = computed(() => this.details().pictures);
  readonly mail = computed(() => this.details().mail);

  /** Asks the server once. After a failure, the next call asks again. */
  load(): Promise<void> {
    this.loading ??= this.ask().catch((error: unknown) => {
      this.loading = null;
      throw error;
    });
    return this.loading;
  }

  /** Asks again, for example after an administrator changed the name. */
  async refresh(): Promise<void> {
    await this.ask();
  }

  private async ask(): Promise<void> {
    this.details.set(await firstValueFrom(this.api.details()));
  }
}
