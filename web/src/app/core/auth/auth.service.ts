import { DOCUMENT } from '@angular/common';
import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Observable, finalize, map, of, shareReplay, tap } from 'rxjs';
import { APP_CONFIG } from '../config/app-config';
import {
  AuthResponse,
  LoginRequest,
  ProblemDetails,
  RegisterRequest,
  RegistrationResponse,
  User,
} from '../models/api.models';
import { SessionStorage } from './session-storage';

/** Holds the logged-in user as a signal; components read it, only this service changes it. */
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly config = inject(APP_CONFIG);
  private readonly storage = inject(SessionStorage);
  private readonly document = inject(DOCUMENT);

  private readonly session = signal<AuthResponse | null>(this.restoreSession());

  readonly currentUser = computed<User | null>(() => this.session()?.user ?? null);
  readonly isAuthenticated = computed(() => this.session() !== null);

  /** With an unconfirmed e-mail it fails with a 403 (see {@link isEmailNotConfirmed}) and a code is sent. */
  login(request: LoginRequest): Observable<User> {
    return this.logIn('login', request);
  }

  /** Creates the account and e-mails a code. The user logs in by confirming it ({@link verifyEmail}). */
  register(request: RegisterRequest): Observable<RegistrationResponse> {
    return this.http.post<RegistrationResponse>(
      `${this.config.authApiUrl}/auth/register`,
      request,
      {
        headers: this.languageHeader(),
      },
    );
  }

  /** Confirms the e-mail with the code sent to it, and logs in. */
  verifyEmail(email: string, code: string): Observable<User> {
    return this.logIn('verify-email', { email, code });
  }

  /** Sends a new confirmation code (the API waits a minute between e-mails). */
  resendVerification(email: string): Observable<void> {
    return this.http.post<void>(
      `${this.config.authApiUrl}/auth/resend-verification`,
      { email },
      {
        headers: this.languageHeader(),
      },
    );
  }

  /** "Forgot my password": e-mails a reset code, if the e-mail has an account. */
  forgotPassword(email: string): Observable<void> {
    return this.http.post<void>(
      `${this.config.authApiUrl}/auth/forgot-password`,
      { email },
      {
        headers: this.languageHeader(),
      },
    );
  }

  /** Sets a new password with the reset code, and logs in. */
  resetPassword(email: string, code: string, newPassword: string): Observable<User> {
    return this.logIn('reset-password', { email, code, newPassword });
  }

  /** "Try the demo": the API creates a private copy of the demo data and logs in as its Alice. */
  startDemo(): Observable<User> {
    return this.http.post<AuthResponse>(`${this.config.authApiUrl}/auth/demo`, null).pipe(
      tap((session) => this.start(session)),
      map((session) => session.user),
    );
  }

  /** Changes the current user's name, and keeps the session's copy in step. */
  updateProfile(name: string): Observable<User> {
    return this.http
      .put<User>(`${this.config.authApiUrl}/auth/me`, { name })
      .pipe(tap((user) => this.replaceUser(user)));
  }

  /** 400 with a "currentPassword" field error when the current password is wrong. */
  changePassword(currentPassword: string, newPassword: string): Observable<void> {
    return this.http.post<void>(`${this.config.authApiUrl}/auth/change-password`, {
      currentPassword,
      newPassword,
    });
  }

  /** Sets (normalized, see core/pix) or removes (null) the user's Pix key. */
  updatePixKey(pixKey: string | null): Observable<User> {
    return this.http
      .put<User>(`${this.config.authApiUrl}/auth/me/pix-key`, { pixKey })
      .pipe(tap((user) => this.replaceUser(user)));
  }

  /** Sets the profile photo (already shrunk), and keeps the session's copy in step. */
  updatePhoto(photo: Blob): Observable<User> {
    const form = new FormData();
    form.append('file', photo, 'photo.jpg');
    return this.http
      .put<User>(`${this.config.apiUrl}/me/photo`, form)
      .pipe(tap((user) => this.replaceUser(user)));
  }

  removePhoto(): Observable<User> {
    return this.http
      .delete<User>(`${this.config.apiUrl}/me/photo`)
      .pipe(tap((user) => this.replaceUser(user)));
  }

  /**
   * Deletes the account for good and ends the session. 400 with a "password" field error when the
   * password is wrong.
   */
  deleteAccount(password: string): Observable<void> {
    return this.http.post<void>(`${this.config.authApiUrl}/auth/delete-account`, { password }).pipe(
      tap(() => {
        this.session.set(null);
        this.storage.clear();
      }),
    );
  }

  /**
   * An access token that is still good: the current one, or a new one traded for the refresh token
   * when it is about to expire. Emits null when there is no session left (it ended or can't be renewed).
   * Several requests at once share a single refresh.
   */
  freshAccessToken(): Observable<string | null> {
    const session = this.session();
    if (!session || isExpired(session)) {
      if (session) this.logout();
      return of(null);
    }
    return expiresSoon(session) ? this.refresh() : of(session.accessToken);
  }

  private refreshing: Observable<string | null> | null = null;

  /**
   * Trades the refresh token for a new session. Emits the new access token, or null (after logging out)
   * if the session can't be renewed.
   */
  refresh(): Observable<string | null> {
    const refreshToken = this.session()?.refreshToken;
    if (!refreshToken) {
      this.logout();
      return of(null);
    }
    this.refreshing ??= this.http
      .post<AuthResponse>(`${this.config.authApiUrl}/auth/refresh`, { refreshToken })
      .pipe(
        tap({
          next: (session) => this.start(session),
          error: (error: unknown) => {
            // Only a rejected token ends the session: offline, it's kept to try again later.
            if (error instanceof HttpErrorResponse && error.status === 401) this.logout();
          },
        }),
        map((session) => session.accessToken),
        finalize(() => (this.refreshing = null)),
        shareReplay(1),
      );
    return this.refreshing;
  }

  logout(): void {
    const session = this.session();
    if (session?.refreshToken) {
      // Ends this session on the server too. Not awaited: logging out never waits for the network.
      this.http
        .post(`${this.config.authApiUrl}/auth/logout`, { refreshToken: session.refreshToken })
        .subscribe({ error: () => undefined });
    }
    if (session?.user.isDemo) {
      // Throws the demo copy away. Not awaited: logging out never waits for the network, and copies
      // that are left behind (offline, closed tab) are deleted by the API after a few hours anyway.
      this.http
        .delete(`${this.config.authApiUrl}/auth/demo`, {
          headers: { Authorization: `Bearer ${session.accessToken}` },
        })
        .subscribe({ error: () => undefined });
    }
    this.session.set(null);
    this.storage.clear();
  }

  /** The current access token (maybe expired: see {@link freshAccessToken}), or null when logged out. */
  accessToken(): string | null {
    return this.hasValidSession() ? this.session()!.accessToken : null;
  }

  /** Logged in, with a session that can still be used or renewed (an ended one logs out). */
  hasValidSession(): boolean {
    const session = this.session();
    if (session && isExpired(session)) {
      this.logout();
      return false;
    }
    return session !== null;
  }

  private logIn(endpoint: string, body: object): Observable<User> {
    return this.http
      .post<AuthResponse>(`${this.config.authApiUrl}/auth/${endpoint}`, body, {
        headers: this.languageHeader(),
      })
      .pipe(
        tap((session) => this.start(session)),
        map((session) => session.user),
      );
  }

  /** E-mails go out in the app's current language (set on <html lang> by the LanguageService). */
  private languageHeader(): Record<string, string> {
    return { 'Accept-Language': this.document.documentElement.lang || 'en' };
  }

  private replaceUser(user: User): void {
    const session = this.session();
    if (session) {
      this.start({ ...session, user: { ...session.user, ...user } });
    }
  }

  private start(session: AuthResponse): void {
    this.session.set(session);
    this.storage.save(session);
  }

  private restoreSession(): AuthResponse | null {
    const stored = this.storage.load();
    if (stored && isExpired(stored)) {
      this.storage.clear();
      return null;
    }
    return stored;
  }
}

/** The whole session is over: the refresh token (or, without one, the access token) has expired. */
function isExpired(session: AuthResponse): boolean {
  const end = session.refreshTokenExpiresAt ?? session.expiresAt;
  return new Date(end).getTime() <= Date.now();
}

/** The access token expires within a minute: time to renew it. */
function expiresSoon(session: AuthResponse): boolean {
  return new Date(session.expiresAt).getTime() - 60_000 <= Date.now();
}

/** The login failed only because the e-mail isn't confirmed yet: a code was just sent to it. */
export function isEmailNotConfirmed(error: unknown): boolean {
  return (
    error instanceof HttpErrorResponse &&
    error.status === 403 &&
    (error.error as ProblemDetails | null)?.title === 'Email not confirmed'
  );
}
