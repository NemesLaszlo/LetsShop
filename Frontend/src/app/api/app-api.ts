import { Observable } from 'rxjs';

/** How the shop takes payments: not at all yet, simulated without money, or through Stripe. */
export type PaymentMode = 'NotConfigured' | 'Demo' | 'Stripe';

/** Null where the shop has no such page. */
export interface ShopLinks {
  contact: string | null;
  terms: string | null;
  privacy: string | null;
  returns: string | null;
}

/** What the pages need to know before anybody signs in. */
export interface AppDetails {
  name: string;
  /** The address of the logo. Null: the one in core/app-info.ts. */
  logo: string | null;
  version: string;
  /** The demo data is on. The sign-in page then says with which name to look around. */
  demo: boolean;
  shop: {
    /** Such as "usd". */
    currency: string;
    /** How many digits of an amount stand behind the decimal point. */
    currencyDigits: number;
    /** Where the shop ships to: codes such as "US". */
    countries: string[];
    /** How long an unpaid order holds its goods. */
    reservationMinutes: number;
    links: ShopLinks;
  };
  payments: {
    mode: PaymentMode;
    /** Only with the mode "Stripe". */
    publishableKey: string | null;
    /** Test keys, with which no money moves. Only with the mode "Stripe". */
    isTest: boolean | null;
  };
  pictures: { maxUploadBytes: number; maxPictures: number };
  /** The shop can send emails. */
  mail: boolean;
}

export abstract class AppApi {
  abstract details(): Observable<AppDetails>;
}
