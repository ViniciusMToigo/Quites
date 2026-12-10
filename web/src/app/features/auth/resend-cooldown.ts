import { DestroyRef, inject, signal } from '@angular/core';

/** The API sends at most one code a minute, so "Send again" waits that long too. */
export const RESEND_SECONDS = 60;

/** A countdown for the "Send the code again" button. Create it in a component's injection context. */
export class ResendCooldown {
  readonly secondsLeft = signal(0);
  private timer: ReturnType<typeof setInterval> | undefined;

  constructor() {
    inject(DestroyRef).onDestroy(() => clearInterval(this.timer));
  }

  start(seconds = RESEND_SECONDS): void {
    clearInterval(this.timer);
    this.secondsLeft.set(seconds);
    this.timer = setInterval(() => {
      this.secondsLeft.update((left) => Math.max(0, left - 1));
      if (this.secondsLeft() === 0) {
        clearInterval(this.timer);
      }
    }, 1000);
  }
}
