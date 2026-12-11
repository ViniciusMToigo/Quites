import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { ALICE, TEST_CONFIG, sessionFor } from '../../../testing/test-config';
import { APP_CONFIG } from '../config/app-config';
import { authInterceptor } from './auth.interceptor';
import { AuthService } from './auth.service';

describe('authInterceptor', () => {
  let http: HttpClient;
  let httpTesting: HttpTestingController;

  function setUp(loggedIn: boolean, session: object = sessionFor(ALICE)): void {
    localStorage.clear();
    if (loggedIn) {
      localStorage.setItem('quites.session', JSON.stringify(session));
    }
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
        { provide: APP_CONFIG, useValue: TEST_CONFIG },
      ],
    });
    http = TestBed.inject(HttpClient);
    httpTesting = TestBed.inject(HttpTestingController);
  }

  afterEach(() => httpTesting.verify());

  it('adds the bearer token to requests for our APIs', () => {
    setUp(true);

    http.get(`${TEST_CONFIG.apiUrl}/groups`).subscribe();

    const request = httpTesting.expectOne(`${TEST_CONFIG.apiUrl}/groups`);
    expect(request.request.headers.get('Authorization')).toBe(`Bearer token-for-${ALICE.id}`);
    request.flush([]);
  });

  it('never sends the token to other hosts', () => {
    setUp(true);

    http.get('https://example.com/data').subscribe();

    const request = httpTesting.expectOne('https://example.com/data');
    expect(request.request.headers.has('Authorization')).toBe(false);
    request.flush({});
  });

  it('sends no Authorization header when logged out', () => {
    setUp(false);

    http.get(`${TEST_CONFIG.apiUrl}/groups`).subscribe({ error: () => undefined });

    const request = httpTesting.expectOne(`${TEST_CONFIG.apiUrl}/groups`);
    expect(request.request.headers.has('Authorization')).toBe(false);
    request.flush(null, { status: 401, statusText: 'Unauthorized' });
  });

  it('logs out and redirects to login when the API rejects the token', () => {
    setUp(true);
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);

    http.get(`${TEST_CONFIG.apiUrl}/groups`).subscribe({ error: () => undefined });
    httpTesting
      .expectOne(`${TEST_CONFIG.apiUrl}/groups`)
      .flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(TestBed.inject(AuthService).isAuthenticated()).toBe(false);
    expect(navigate).toHaveBeenCalledWith(['/login'], expect.anything());
  });

  const refreshUrl = `${TEST_CONFIG.authApiUrl}/auth/refresh`;
  const inAWeek = new Date(Date.now() + 7 * 86_400_000).toISOString();
  const renewed = {
    ...sessionFor(ALICE),
    accessToken: 'new-token',
    refreshToken: 'refresh-2',
    refreshTokenExpiresAt: inAWeek,
  };

  it('renews an expired access token with the refresh token before the request', () => {
    setUp(true, {
      ...sessionFor(ALICE, -5),
      refreshToken: 'refresh-1',
      refreshTokenExpiresAt: inAWeek,
    });

    http.get(`${TEST_CONFIG.apiUrl}/groups`).subscribe();
    const refresh = httpTesting.expectOne(refreshUrl);
    expect(refresh.request.body).toEqual({ refreshToken: 'refresh-1' });
    refresh.flush(renewed);

    const request = httpTesting.expectOne(`${TEST_CONFIG.apiUrl}/groups`);
    expect(request.request.headers.get('Authorization')).toBe('Bearer new-token');
    request.flush([]);
  });

  it('retries once with a renewed token when the API rejects the current one', () => {
    setUp(true, {
      ...sessionFor(ALICE),
      refreshToken: 'refresh-1',
      refreshTokenExpiresAt: inAWeek,
    });
    let result: unknown;

    http.get(`${TEST_CONFIG.apiUrl}/groups`).subscribe((body) => (result = body));
    httpTesting
      .expectOne(`${TEST_CONFIG.apiUrl}/groups`)
      .flush(null, { status: 401, statusText: 'Unauthorized' });
    httpTesting.expectOne(refreshUrl).flush(renewed);
    const retry = httpTesting.expectOne(`${TEST_CONFIG.apiUrl}/groups`);
    expect(retry.request.headers.get('Authorization')).toBe('Bearer new-token');
    retry.flush(['ok']);

    expect(result).toEqual(['ok']);
    expect(TestBed.inject(AuthService).isAuthenticated()).toBe(true);
  });

  it('logs out when the refresh token is refused too', () => {
    setUp(true, {
      ...sessionFor(ALICE),
      refreshToken: 'refresh-1',
      refreshTokenExpiresAt: inAWeek,
    });
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);

    http.get(`${TEST_CONFIG.apiUrl}/groups`).subscribe({ error: () => undefined });
    httpTesting
      .expectOne(`${TEST_CONFIG.apiUrl}/groups`)
      .flush(null, { status: 401, statusText: 'Unauthorized' });
    httpTesting.expectOne(refreshUrl).flush(null, { status: 401, statusText: 'Unauthorized' });
    httpTesting.match(`${TEST_CONFIG.authApiUrl}/auth/logout`).forEach((r) => r.flush(null));

    expect(TestBed.inject(AuthService).isAuthenticated()).toBe(false);
    expect(navigate).toHaveBeenCalledWith(['/login'], expect.anything());
  });
});
