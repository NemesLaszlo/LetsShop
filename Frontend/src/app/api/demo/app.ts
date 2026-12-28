import { Injectable } from '@angular/core';
import { Observable, throwError } from 'rxjs';
import { answer, scenario } from '@services/api/demo/data/scenario';
import { AppError } from '../../core/http/app-error';
import { AppApi, AppDetails } from '../app-api';

/** Where the shop ships to. */
export const countries = ['US', 'CA'];

@Injectable()
export class DemoAppApi extends AppApi {
  details(): Observable<AppDetails> {
    if (scenario().failStart) return throwError(() => new AppError('offline'));
    return answer(() => {
      const mode = scenario().payments ?? 'Demo';
      const isStripe = mode === 'Stripe';
      const links = {
        contact: 'mailto:hello@example.com',
        terms: 'https://example.com/terms',
        privacy: 'https://example.com/privacy',
        returns: 'https://example.com/returns',
      };
      const none = { contact: null, terms: null, privacy: null, returns: null };
      return {
        name: 'LetsShop',
        logo: null,
        version: '2.0.0',
        demo: true,
        shop: {
          currency: 'usd',
          currencyDigits: 2,
          countries,
          reservationMinutes: 30,
          links: scenario().empty ? none : links,
        },
        // Not the key of anybody. The browser tests answer in place of Stripe.
        payments: {
          mode,
          publishableKey: isStripe ? 'pk_test_demo' : null,
          isTest: isStripe ? true : null,
        },
        pictures: { maxUploadBytes: 10_000_000, maxPictures: 8 },
        mail: !scenario().empty,
      };
    });
  }
}
