import { HttpErrorResponse } from '@angular/common/http';
import { errorKey, fieldErrors } from './problem-details';

describe('problem-details', () => {
  const httpError = (status: number, error: unknown = null) =>
    new HttpErrorResponse({ status, error });

  it('picks a generic message by HTTP status', () => {
    expect(errorKey(httpError(403))).toBe('errors.forbidden');
    expect(errorKey(httpError(404))).toBe('errors.notFound');
    expect(errorKey(httpError(429))).toBe('errors.tooManyRequests');
  });

  it('lets the screen say what a status means there', () => {
    expect(errorKey(httpError(401), { 401: 'auth.login.invalidCredentials' })).toBe(
      'auth.login.invalidCredentials',
    );
  });

  it('explains when the API cannot be reached', () => {
    expect(errorKey(httpError(0))).toBe('errors.network');
  });

  it('falls back to a generic message for unknown errors', () => {
    expect(errorKey(new Error('boom'))).toBe('errors.unexpected');
    expect(errorKey(httpError(500, 'not json'))).toBe('errors.unexpected');
  });

  it('lists the fields the API rejected', () => {
    const error = httpError(400, {
      title: 'One or more validation errors occurred.',
      errors: { name: ['Name is required.'], email: ['Email is invalid.'] },
    });

    expect(fieldErrors(error)).toEqual(['name', 'email']);
    expect(fieldErrors(new Error('boom'))).toEqual([]);
  });
});
