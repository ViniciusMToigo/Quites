import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { provideServiceWorker } from '@angular/service-worker';
import { Capacitor } from '@capacitor/core';
import {
  ApplicationConfig,
  inject,
  isDevMode,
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
import { AppInstall } from './core/pwa/app-install';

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
    // Installable web app (PWA): the service worker keeps the app's files for fast, offline-capable
    // starts. Not in development (it would cache stale code) nor in the Android app (it has its own).
    provideServiceWorker('ngsw-worker.js', {
      enabled: !isDevMode() && !Capacitor.isNativePlatform(),
      registrationStrategy: 'registerWhenStable:30000',
    }),
    // Listens for the browser's install offer and for new versions from the start.
    provideAppInitializer(() => inject(AppInstall).start()),
  ],
};
