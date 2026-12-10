import { HttpClient } from '@angular/common/http';
import { inject } from '@angular/core';
import { APP_CONFIG } from '../config/app-config';

/**
 * Pings both APIs as the app starts, without waiting for the answer.
 *
 * On Render's free plan an idle API sleeps and takes about a minute to wake up. Waking both in
 * parallel while the user is still on the login screen saves that wait on the first real request
 * (otherwise login would wake the Auth API, and only then the first page would wake the other).
 */
export function wakeUpApis(): void {
  const http = inject(HttpClient);
  const config = inject(APP_CONFIG);
  for (const url of [config.authApiUrl, config.apiUrl]) {
    http.get(`${url}/health`).subscribe({ error: () => undefined });
  }
}
