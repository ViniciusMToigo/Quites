import { Injectable, InjectionToken, inject } from '@angular/core';
import { Capacitor } from '@capacitor/core';
import { SecureStoragePlugin } from 'capacitor-secure-storage-plugin';
import { AuthResponse } from '../models/api.models';

const STORAGE_KEY = 'quites.session';

/** Encrypted key-value storage of the device. Missing keys read as null. */
export interface SecureStore {
  get(key: string): Promise<string | null>;
  set(key: string, value: string): Promise<void>;
  remove(key: string): Promise<void>;
}

/**
 * The device's secure storage in the mobile app (Android Keystore, iOS Keychain), null in a browser.
 * The plugin rejects reads of missing keys; that is mapped to null.
 */
export const SECURE_STORE = new InjectionToken<SecureStore | null>('SECURE_STORE', {
  providedIn: 'root',
  factory: () =>
    Capacitor.isNativePlatform()
      ? {
          get: (key) =>
            SecureStoragePlugin.get({ key }).then(
              (result) => result.value,
              () => null,
            ),
          set: async (key, value) => {
            await SecureStoragePlugin.set({ key, value });
          },
          remove: async (key) => {
            await SecureStoragePlugin.remove({ key }).catch(() => undefined);
          },
        }
      : null,
});

/**
 * Persists the session, so reopening the app keeps the user logged in.
 *
 * - Mobile app: the session is encrypted by the device (Android Keystore, iOS Keychain), so other
 *   apps and backups can't read it. That storage is asynchronous, so `hydrate()` reads it into
 *   memory once at startup (an app initializer) and `load()` stays synchronous.
 * - Browser: localStorage. Trade-off: any script on the page can read it, so an XSS bug could
 *   leak the token. The alternative is an httpOnly cookie set by the API, which needs CSRF
 *   protection instead. The token is short-lived (60 min) and Angular escapes all template output.
 */
@Injectable({ providedIn: 'root' })
export class SessionStorage {
  private readonly secure = inject(SECURE_STORE);
  /** In-memory copy of the secure storage (mobile app only). */
  private cached: string | null = null;

  /** Reads the secure storage into memory. Must finish before the session is loaded. */
  async hydrate(): Promise<void> {
    if (!this.secure) {
      return;
    }
    this.cached = await this.secure.get(STORAGE_KEY);

    // Earlier versions of the app kept the session in localStorage: move it, then delete it.
    const legacy = readLocal();
    if (legacy !== null) {
      if (this.cached === null) {
        this.cached = legacy;
        await this.secure.set(STORAGE_KEY, legacy).catch(() => undefined);
      }
      removeLocal();
    }
  }

  load(): AuthResponse | null {
    const raw = this.secure ? this.cached : readLocal();
    try {
      return raw ? (JSON.parse(raw) as AuthResponse) : null;
    } catch {
      return null;
    }
  }

  save(session: AuthResponse): void {
    const raw = JSON.stringify(session);
    if (this.secure) {
      this.cached = raw;
      // If the write fails, the session still works until the app is closed.
      this.secure.set(STORAGE_KEY, raw).catch(() => undefined);
      return;
    }
    try {
      localStorage.setItem(STORAGE_KEY, raw);
    } catch {
      // Storage can be unavailable (private mode, quota). The session still works until a refresh.
    }
  }

  clear(): void {
    if (this.secure) {
      this.cached = null;
      void this.secure.remove(STORAGE_KEY);
      return;
    }
    removeLocal();
  }
}

function readLocal(): string | null {
  try {
    return localStorage.getItem(STORAGE_KEY);
  } catch {
    return null;
  }
}

function removeLocal(): void {
  try {
    localStorage.removeItem(STORAGE_KEY);
  } catch {
    // Nothing to clear.
  }
}
