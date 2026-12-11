import { HttpErrorResponse } from '@angular/common/http';
import { ProblemDetails } from '../models/api.models';

/** Which text to show for an HTTP status, as translation keys. */
export type ErrorKeys = Partial<Record<number, string>>;

const DEFAULT_KEYS: ErrorKeys = {
  400: 'errors.badRequest',
  401: 'errors.unauthorized',
  403: 'errors.forbidden',
  404: 'errors.notFound',
  409: 'errors.conflict',
  429: 'errors.tooManyRequests',
  503: 'errors.unavailable',
};

/**
 * The translation key of the message to show for an error from the APIs.
 *
 * The APIs answer in English, so the app shows its own text, picked by HTTP status. Each screen
 * knows what a status means there and passes it in `byStatus` (on the login form, 401 means a
 * wrong password).
 */
export function errorKey(error: unknown, byStatus: ErrorKeys = {}): string {
  if (!(error instanceof HttpErrorResponse)) {
    return 'errors.unexpected';
  }
  if (error.status === 0) {
    return 'errors.network';
  }
  return byStatus[error.status] ?? DEFAULT_KEYS[error.status] ?? 'errors.unexpected';
}

/** The fields the API rejected (keys are the camelCase request property names). */
export function fieldErrors(error: unknown): string[] {
  const problem =
    error instanceof HttpErrorResponse && error.error !== null && typeof error.error === 'object'
      ? (error.error as ProblemDetails)
      : null;
  return Object.keys(problem?.errors ?? {});
}
