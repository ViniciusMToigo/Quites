import { DOCUMENT } from '@angular/common';
import { Injectable, computed, inject, signal } from '@angular/core';
import { MatSnackBar } from '@angular/material/snack-bar';
import { SwUpdate } from '@angular/service-worker';
import { Capacitor } from '@capacitor/core';
import { filter } from 'rxjs';
import { LanguageService } from '../i18n/language';

/** The browser's install offer (Chrome, Edge, Samsung Internet; not in the DOM typings yet). */
interface InstallPromptEvent extends Event {
  prompt(): Promise<void>;
  userChoice: Promise<{ outcome: 'accepted' | 'dismissed' }>;
}

/** How the app can be installed here: a button, instructions for iPhone, or not at all. */
export type InstallMode = 'prompt' | 'ios' | 'installed' | 'unavailable';

/**
 * Installing Quites as an app from the browser (PWA): keeps the browser's install offer for a button
 * of our own, explains the iPhone way (Share → Add to Home Screen), and tells about new versions.
 */
@Injectable({ providedIn: 'root' })
export class AppInstall {
  private readonly document = inject(DOCUMENT);
  // Only provided with the service worker (see app.config); absent in tests.
  private readonly updates = inject(SwUpdate, { optional: true });
  private readonly snackBar = inject(MatSnackBar);
  private readonly language = inject(LanguageService);

  private readonly offer = signal<InstallPromptEvent | null>(null);
  private readonly standalone = signal(this.isStandalone());

  readonly mode = computed<InstallMode>(() => {
    if (Capacitor.isNativePlatform() || this.standalone()) return 'installed';
    if (this.offer()) return 'prompt';
    return this.isIos() ? 'ios' : 'unavailable';
  });

  start(): void {
    const window = this.document.defaultView;
    if (!window) return;

    window.addEventListener('beforeinstallprompt', (event) => {
      // Not the browser's own mini-bar: the app offers it in its own words, where it fits.
      event.preventDefault();
      this.offer.set(event as InstallPromptEvent);
    });
    window.addEventListener('appinstalled', () => {
      this.offer.set(null);
      this.standalone.set(true);
    });

    if (this.updates?.isEnabled) {
      this.updates.versionUpdates
        .pipe(filter((event) => event.type === 'VERSION_READY'))
        .subscribe(() => this.offerUpdate());
    }
  }

  /** Shows the browser's install dialog. True when the person installed the app. */
  async install(): Promise<boolean> {
    const offer = this.offer();
    if (!offer) return false;
    await offer.prompt();
    const { outcome } = await offer.userChoice;
    // An offer can only be used once.
    this.offer.set(null);
    return outcome === 'accepted';
  }

  private offerUpdate(): void {
    this.snackBar
      .open(
        this.language.translate('install.updateReady'),
        this.language.translate('install.update'),
        { duration: 15_000 },
      )
      .onAction()
      .subscribe(() => this.document.location.reload());
  }

  private isStandalone(): boolean {
    const window = this.document.defaultView;
    return (
      !!window?.matchMedia?.('(display-mode: standalone)').matches ||
      (window?.navigator as { standalone?: boolean } | undefined)?.standalone === true
    );
  }

  /** iPhone and iPad (iPadOS reports itself as a Mac with a touch screen). */
  private isIos(): boolean {
    const navigator = this.document.defaultView?.navigator;
    if (!navigator) return false;
    return (
      /iPhone|iPad|iPod/.test(navigator.userAgent) ||
      (navigator.userAgent.includes('Macintosh') && navigator.maxTouchPoints > 1)
    );
  }
}
