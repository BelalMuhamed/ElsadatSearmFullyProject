import { Injectable, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Observable, catchError, finalize, firstValueFrom, map, of, shareReplay, throwError, timeout } from 'rxjs';
import { ApiClient } from '../api/api-client';
import { ApiError, ClientErrorCodes } from '../api/api.models';
import { AuthResponse, SessionUser, toSessionUser } from './auth.models';
import { TokenStore } from './token-store';

/** The app's own pages for the session. */
export const authPaths = {
  login: '/login',
  changePassword: '/change-password',
  forbidden: '/forbidden',
} as const;

/** How long the app waits at startup to restore a remembered session before showing the login. */
const restoreTimeoutMs = 8000;

/**
 * The signed-in user and the session's lifecycle (FE-S2, D50 a): sign-in, the silent refresh
 * (one call shared by every request that hit 401 at the same time), restore after a reload, and
 * sign-out. Uses today's endpoints; M1 adds `GET /me/permissions` and the refresh cookie (D50 b).
 */
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly api = inject(ApiClient);
  private readonly tokens = inject(TokenStore);
  private readonly router = inject(Router);
  private readonly current = signal<SessionUser | null>(null);
  private pendingRefresh: Observable<string> | null = null;

  /** The signed-in user, or null. */
  readonly user = this.current.asReadonly();

  /** True while someone is signed in. */
  readonly isSignedIn = computed(() => this.current() !== null);

  /** The access token for the `Authorization` header, or null. */
  get accessToken(): string | null {
    return this.tokens.accessToken;
  }

  /** True when a stored refresh token can renew the session. */
  get canRefresh(): boolean {
    return this.tokens.refreshToken !== null;
  }

  /**
   * True when the user may use `permission`. No code (D51: a Sidebar item or route whose module
   * has no code yet) means everyone signed in; the API still enforces its own rules.
   */
  can(permission: string | null | undefined): boolean {
    const user = this.current();
    if (!user) {
      return false;
    }
    return !permission || user.isSuperAdmin || user.permissions.has(permission);
  }

  /** Signs in with a username, email or phone; `remember` keeps the session after the browser closes. */
  login(identifier: string, password: string, remember: boolean): Observable<SessionUser> {
    return this.api
      .post<AuthResponse>('auth/login', { email: identifier.trim(), password })
      .pipe(map((response) => this.start(response, remember)));
  }

  /**
   * Gets a new access token with the stored refresh token. Concurrent callers share one request
   * (the refresh token rotates, so a second call would fail). A refusal from the server ends the
   * session; being offline does not, so the user can retry.
   */
  refresh(): Observable<string> {
    if (this.pendingRefresh) {
      return this.pendingRefresh;
    }
    const token = this.tokens.refreshToken;
    if (!token) {
      return throwError(() => new ApiError(401, 'Common.Unauthorized', ''));
    }
    this.pendingRefresh = this.api.post<AuthResponse>('auth/refresh', { token }).pipe(
      map((response) => {
        this.tokens.replace(response.accessToken, response.refreshToken);
        this.current.set(toSessionUser(response));
        return response.accessToken;
      }),
      catchError((error: unknown) => {
        if (!(error instanceof ApiError && (error.offline || error.code === ClientErrorCodes.unexpected))) {
          this.end();
        }
        return throwError(() => error);
      }),
      finalize(() => (this.pendingRefresh = null)),
      shareReplay({ bufferSize: 1, refCount: false }),
    );
    return this.pendingRefresh;
  }

  /** At startup: brings back a remembered session, or leaves the user signed out. Never fails. */
  async restore(): Promise<void> {
    if (!this.canRefresh) {
      return;
    }
    try {
      await firstValueFrom(this.refresh().pipe(timeout(restoreTimeoutMs)));
    } catch {
      // Signed out (or offline): the guards send the user to the login screen.
    }
  }

  /** Signs out on the server (best effort) and here, then shows the login screen. */
  logout(): Observable<void> {
    const token = this.tokens.refreshToken;
    const serverCall = token && this.tokens.accessToken ? this.api.post<unknown>('auth/logout', { token }) : of(null);
    return serverCall.pipe(
      catchError(() => of(null)),
      map(() => undefined),
      finalize(() => {
        this.end();
        void this.router.navigateByUrl(authPaths.login);
      }),
    );
  }

  /** The session ended on the server: back to the login screen, then to `returnUrl` after sign-in. */
  sessionExpired(returnUrl: string = this.router.url): void {
    this.end();
    void this.router.navigate([authPaths.login], { queryParams: { returnUrl: safeReturnUrl(returnUrl) } });
  }

  /** The user changed the initial password (M1 screen): the app opens normally from now on. */
  passwordChanged(): void {
    const user = this.current();
    if (user) {
      this.current.set({ ...user, mustChangePassword: false });
    }
  }

  private start(response: AuthResponse, remember: boolean): SessionUser {
    this.tokens.save(response.accessToken, response.refreshToken, remember);
    const user = toSessionUser(response);
    this.current.set(user);
    return user;
  }

  private end(): void {
    this.tokens.clear();
    this.current.set(null);
  }
}

/**
 * Only a path inside this app may follow sign-in (`/sales/invoices?x=1`); anything else — another
 * site, `//host`, a protocol — becomes the home page, so a crafted link can't send users away.
 */
export function safeReturnUrl(url: string | null | undefined): string {
  if (!url || !url.startsWith('/') || url.startsWith('//') || url.startsWith('/\\') || url.startsWith(authPaths.login)) {
    return '/';
  }
  return url;
}
