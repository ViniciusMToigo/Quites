import { InjectionToken } from '@angular/core';
import { Capacitor } from '@capacitor/core';
import { environment } from '../../../environments/environment';

export interface AppConfig {
  /** Base URL of the Auth API (register, login, current user). */
  authApiUrl: string;
  /** Base URL of the Expenses API (groups, expenses, balances). */
  apiUrl: string;
  /** Public address of the web app, used in links shared with other people (invites). */
  webUrl: string;
}

/**
 * Inside the Android emulator, "localhost" is the emulator itself. Its alias for the
 * developer's machine, where the APIs run, is 10.0.2.2. The browser and iOS keep "localhost".
 */
export const ANDROID_EMULATOR_HOST = '10.0.2.2';

/** Adapts the configured API URLs to the platform the app is running on. */
export function resolveAppConfig(config: AppConfig, platform: string): AppConfig {
  if (platform !== 'android') {
    return config;
  }

  const toEmulatorHost = (url: string) =>
    url.replace('//localhost:', `//${ANDROID_EMULATOR_HOST}:`);

  return {
    ...config,
    authApiUrl: toEmulatorHost(config.authApiUrl),
    apiUrl: toEmulatorHost(config.apiUrl),
  };
}

/** Injected instead of importing `environment` everywhere, so tests can provide their own URLs. */
export const APP_CONFIG = new InjectionToken<AppConfig>('APP_CONFIG', {
  providedIn: 'root',
  // "web" in the browser, "android" or "ios" inside the Capacitor app.
  factory: () => resolveAppConfig(environment, Capacitor.getPlatform()),
});
