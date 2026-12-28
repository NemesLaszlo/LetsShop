import { provideHttpClient, withInterceptors } from '@angular/common/http';
import {
  ApplicationConfig,
  provideBrowserGlobalErrorListeners,
  provideZonelessChangeDetection,
} from '@angular/core';
import {
  provideRouter,
  TitleStrategy,
  withComponentInputBinding,
  withInMemoryScrolling,
  withNavigationErrorHandler,
  withPreloading,
} from '@angular/router';
import { PageTitleService } from '@services/app/page-title.service';
import { apiProviders } from './api/providers';
import { routes } from './app.routes';
import { showServerError } from './core/guards';
import { errorInterceptor } from './core/http/error-interceptor';
import { PreloadPages } from './core/preload';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideZonelessChangeDetection(),
    provideHttpClient(withInterceptors([errorInterceptor])),
    provideRouter(
      routes,
      withComponentInputBinding(),
      withInMemoryScrolling({ scrollPositionRestoration: 'enabled' }),
      withPreloading(PreloadPages),
      withNavigationErrorHandler(showServerError),
    ),
    { provide: TitleStrategy, useExisting: PageTitleService },
    apiProviders,
  ],
};
