import { provideHttpClient, withInterceptors } from '@angular/common/http';
import {
  ApplicationConfig,
  inject,
  provideAppInitializer,
  provideBrowserGlobalErrorListeners,
} from '@angular/core';
import { MatIconRegistry } from '@angular/material/icon';
import { provideRouter, withComponentInputBinding } from '@angular/router';
import { routes } from './app.routes';
import { authInterceptor } from './core/auth/auth.interceptor';
import { SessionStorage } from './core/auth/session-storage';
import { wakeUpApis } from './core/http/wake-up-apis';
import { provideI18n } from './core/i18n/language';

import { serverWaitInterceptor } from './core/http/server-wait';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    // Route params (e.g. :groupId) are passed straight into component inputs.
    provideRouter(routes, withComponentInputBinding()),
    provideHttpClient(withInterceptors([serverWaitInterceptor, authInterceptor])),
    // Texts in Portuguese, English and Spanish; the language can change while the app is open.
    provideI18n(),
    // In the mobile app the session lives in the device's secure storage, which is asynchronous:
    // read it before the first navigation, so the route guards already know who is logged in.
    provideAppInitializer(() => inject(SessionStorage).hydrate()),
    // Not awaited: starts waking the hosted APIs while the first screen loads.
    provideAppInitializer(wakeUpApis),
    // index.html loads the "Material Symbols Outlined" icon font.
    provideAppInitializer(() => {
      inject(MatIconRegistry).setDefaultFontSetClass('material-symbols-outlined');
    }),
  ],
};
