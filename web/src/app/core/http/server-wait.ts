import { HttpInterceptorFn } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { finalize } from 'rxjs';
import { APP_CONFIG } from '../config/app-config';

/** A request to our APIs taking longer than this probably means the server is waking up. */
export const SLOW_AFTER_MS = 3000;

/**
 * Knows when our APIs are slow to answer. On Render's free plan an idle API sleeps and the first
 * request takes up to a minute: instead of a page that seems stuck, the app says what is going on.
 */
@Injectable({ providedIn: 'root' })
export class ServerWait {
  private readonly slow = signal(0);

  /** At least one request has been waiting for a while. */
  readonly waiting = computed(() => this.slow() > 0);

  /** Call when a request starts; call the returned function when it ends (in any way). */
  track(): () => void {
    let marked = false;
    const timer = setTimeout(() => {
      marked = true;
      this.slow.update((count) => count + 1);
    }, SLOW_AFTER_MS);
    return () => {
      clearTimeout(timer);
      if (marked) this.slow.update((count) => count - 1);
    };
  }
}

/** Tracks every request to our APIs in {@link ServerWait}. */
export const serverWaitInterceptor: HttpInterceptorFn = (request, next) => {
  const config = inject(APP_CONFIG);
  if (!request.url.startsWith(config.apiUrl) && !request.url.startsWith(config.authApiUrl)) {
    return next(request);
  }
  const done = inject(ServerWait).track();
  return next(request).pipe(finalize(done));
};
