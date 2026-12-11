import { HttpErrorResponse, HttpInterceptorFn, HttpRequest } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, switchMap, throwError } from 'rxjs';
import { APP_CONFIG } from '../config/app-config';
import { AuthService } from './auth.service';

/** Auth endpoints that must not wait for (or trigger) a session refresh. */
const NO_REFRESH = ['/auth/refresh', '/auth/logout', '/auth/login', '/auth/register', '/auth/demo'];

/**
 * Adds the access token to requests for our own APIs (never to third-party URLs). An access token that
 * is about to expire is renewed first with the refresh token, and a request the API still rejects is
 * retried once with a new one; only when the session can't be renewed does the user go back to login.
 */
export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const auth = inject(AuthService);
  const router = inject(Router);
  const config = inject(APP_CONFIG);

  const isOurApi =
    request.url.startsWith(config.apiUrl) || request.url.startsWith(config.authApiUrl);
  if (!isOurApi || request.headers.has('Authorization')) {
    return next(request);
  }
  if (NO_REFRESH.some((path) => request.url.includes(path))) {
    const token = auth.accessToken();
    return next(token ? withToken(request, token) : request);
  }

  const endSession = (error: unknown) => {
    auth.logout();
    void router.navigate(['/login'], { queryParams: { returnUrl: router.url } });
    return throwError(() => error);
  };

  return auth.freshAccessToken().pipe(
    switchMap((token) =>
      next(token ? withToken(request, token) : request).pipe(
        catchError((error: unknown) => {
          // Only a rejected token matters here; a 401 without one is just a wrong password.
          if (!(error instanceof HttpErrorResponse && error.status === 401 && token)) {
            return throwError(() => error);
          }
          return auth.refresh().pipe(
            // Renewing was refused: the session is over. Offline: just report the original error.
            catchError((refreshError: unknown) =>
              refreshError instanceof HttpErrorResponse && refreshError.status === 401
                ? endSession(error)
                : throwError(() => error),
            ),
            switchMap((fresh) => (fresh ? next(withToken(request, fresh)) : endSession(error))),
          );
        }),
      ),
    ),
  );
};

function withToken(request: HttpRequest<unknown>, token: string): HttpRequest<unknown> {
  return request.clone({ setHeaders: { Authorization: `Bearer ${token}` } });
}
