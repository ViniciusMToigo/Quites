import { DOCUMENT } from '@angular/common';
import { Injectable, inject, signal } from '@angular/core';

/** "system" follows the device (and changes with it); the others are fixed. */
export type ThemeMode = 'system' | 'light' | 'dark';

export const THEME_MODES: ThemeMode[] = ['system', 'light', 'dark'];

const STORAGE_KEY = 'quites.theme';

/**
 * Light or dark mode. Material's colors use CSS light-dark(), so switching is just the `color-scheme`
 * of <html> (see styles.scss). The choice is remembered on this device.
 */
@Injectable({ providedIn: 'root' })
export class ThemeService {
  private readonly document = inject(DOCUMENT);
  private readonly current = signal<ThemeMode>(savedMode());

  readonly mode = this.current.asReadonly();

  constructor() {
    this.apply(this.current());
  }

  use(mode: ThemeMode): void {
    this.current.set(mode);
    this.apply(mode);
    try {
      localStorage.setItem(STORAGE_KEY, mode);
    } catch {
      // Storage can be unavailable (private mode); the choice then lasts for this visit only.
    }
  }

  private apply(mode: ThemeMode): void {
    this.document.documentElement.style.colorScheme = mode === 'system' ? 'light dark' : mode;
  }
}

function savedMode(): ThemeMode {
  try {
    const saved = localStorage.getItem(STORAGE_KEY);
    return THEME_MODES.includes(saved as ThemeMode) ? (saved as ThemeMode) : 'system';
  } catch {
    return 'system';
  }
}
