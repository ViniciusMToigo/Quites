import {
  Component,
  DestroyRef,
  DOCUMENT,
  InjectionToken,
  afterNextRender,
  inject,
  output,
} from '@angular/core';
import { Capacitor } from '@capacitor/core';
import { SplashScreen } from '@capacitor/splash-screen';

/** True when the app runs inside the Android or iOS shell, false in a browser. */
export const IS_NATIVE_APP = new InjectionToken<boolean>('IS_NATIVE_APP', {
  providedIn: 'root',
  factory: () => Capacitor.isNativePlatform(),
});

/** Hides the native launch screen. It stays up until the web app is ready to take over. */
export const HIDE_NATIVE_SPLASH = new InjectionToken<() => Promise<void>>('HIDE_NATIVE_SPLASH', {
  providedIn: 'root',
  factory: () => () => SplashScreen.hide({ fadeOutDuration: 0 }),
});

/** True when the user asked the system to reduce motion. */
export const PREFERS_REDUCED_MOTION = new InjectionToken<boolean>('PREFERS_REDUCED_MOTION', {
  providedIn: 'root',
  factory: () =>
    inject(DOCUMENT).defaultView?.matchMedia?.('(prefers-reduced-motion: reduce)').matches ?? false,
});

/** Total length of the CSS animation in opening-animation.scss, in milliseconds. */
export const OPENING_ANIMATION_MS = 2300;

/**
 * Opening animation of the mobile app: the banknote from the launch screen shakes and tears in
 * half, then fades into the app. It starts exactly where the native launch screen leaves off
 * (same color, same note, same size), so the hand-over is invisible.
 */
@Component({
  selector: 'app-opening-animation',
  templateUrl: './opening-animation.html',
  styleUrl: './opening-animation.scss',
  host: { 'aria-hidden': 'true' },
})
export class OpeningAnimation {
  /** Emits once the animation is over and the overlay can be removed. */
  readonly finished = output<void>();

  constructor() {
    const hideNativeSplash = inject(HIDE_NATIVE_SPLASH);
    const reducedMotion = inject(PREFERS_REDUCED_MOTION);
    const destroyRef = inject(DestroyRef);

    afterNextRender(() => {
      // The overlay now covers the screen, identical to the launch screen, so it can go away.
      void hideNativeSplash();

      if (reducedMotion) {
        this.finished.emit();
        return;
      }
      const timer = setTimeout(() => this.finished.emit(), OPENING_ANIMATION_MS);
      destroyRef.onDestroy(() => clearTimeout(timer));
    });
  }
}
