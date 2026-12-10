import { Injectable, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Observable, catchError, finalize, firstValueFrom, map, of, shareReplay, switchMap, throwError, timeout } from 'rxjs';
import { ApiClient } from '../api/api-client';
import { ApiError, ClientErrorCodes } from '../api/api.models';
import { AuthResponse, MyPermissions, SessionUser, toSessionUser } from './auth.models';
import { TokenStore } from './token-store';

/** The app's own pages for the session. */
export const authPaths = {
  login: '/login',
  forgotPassword: '/forgot-password',
  changePassword: '/change-password',
  forbidden: '/forbidden',
} as const;

/** The API paths of the session. */
export const authApi = {
  login: 'auth/login',
  refresh: 'auth/refresh',
  logout: 'auth/logout',
  forgotPassword: 'auth/forgot-password',
  password: 'me/password',
  permissions: 'me/permissions',
} as const;

/** How long the app waits at startup to restore a remembered session before showing the login. */
const restoreTimeoutMs = 8000;

/** The refresh cookie travels with the auth calls, even if the API is served from another origin. */
const withCookie = { withCredentials: true } as const;

/**
 * The signed-in user and the session's lifecycle (M1-S3, D50 b, D3): sign-in, the silent refresh (one
 * call shared by every request that hit 401 at the same time), restore after a reload, and sign-out.
 * The refresh token is an HttpOnly cookie the page never sees; the permissions come from
 * `GET /api/me/permissions` after every sign-in and refresh.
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

  /** True when a refresh cookie may exist to renew the session. */
  get canRefresh(): boolean {
    return this.tokens.hasSession;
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
      .post<AuthResponse>(
        authApi.login,
        { identifier: identifier.trim(), password, rememberMe: remember, client: 'web' },
        withCookie,
      )
      .pipe(
        switchMap((response) => {
          this.tokens.save(response.accessToken, remember);
          return this.loadUser(response);
        }),
        catchError((error: unknown) => {
          this.end();
          return throwError(() => error);
        }),
      );
  }

  /**
   * Gets a new access token with the refresh cookie. Concurrent callers share one request (the
   * refresh token rotates, so a second call would fail). A refusal from the server ends the
   * session; being offline does not, so the user can retry.
   */
  refresh(): Observable<string> {
    if (this.pendingRefresh) {
      return this.pendingRefresh;
    }
    if (!this.tokens.hasSession) {
      return throwError(() => new ApiError(401, 'Auth.SessionExpired', ''));
    }
    this.pendingRefresh = this.api.post<AuthResponse>(authApi.refresh, {}, withCookie).pipe(
      switchMap((response) => {
        this.tokens.replace(response.accessToken);
        return this.loadUser(response).pipe(map(() => response.accessToken));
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

  /** Signs out on the server (best effort; it drops the cookie) and here, then shows the login screen. */
  logout(): Observable<void> {
    const serverCall = this.tokens.accessToken ? this.api.post<unknown>(authApi.logout, {}, withCookie) : of(null);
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

  /**
   * Asks the administrator for a temporary password (screen 2). The server gives the same answer
   * whether the account exists or not, so there is nothing to tell the screen apart from «sent».
   */
  forgotPassword(identifier: string): Observable<void> {
    return this.api.post<unknown>(authApi.forgotPassword, { identifier: identifier.trim() }).pipe(map(() => undefined));
  }

  /**
   * Changes my password (M1-S4): every other session ends and this one gets new tokens, kept as
   * «افتكرني» was at sign-in. Also lifts the initial password's «must change» (D17).
   */
  changePassword(currentPassword: string, newPassword: string): Observable<void> {
    return this.api
      .put<AuthResponse>(
        authApi.password,
        { currentPassword, newPassword, client: 'web', rememberMe: this.tokens.remembered },
        withCookie,
      )
      .pipe(
        map((response) => {
          this.tokens.replace(response.accessToken);
          const user = this.current();
          if (user) {
            this.current.set({ ...user, mustChangePassword: false });
          }
        }),
      );
  }

  /**
   * Reads the signed-in user's permissions again (D90): an administrator may have changed them since
   * the sign-in. The Sidebar follows by itself.
   */
  reloadAccess(): Observable<void> {
    return this.api.get<MyPermissions>(authApi.permissions).pipe(
      map((access) => {
        const user = this.current();
        if (user) {
          this.current.set({
            ...user,
            isSuperAdmin: access.isSuperAdmin,
            permissions: new Set(access.permissions),
            mustChangePassword: access.mustChangePassword,
          });
        }
      }),
    );
  }

  /** Reads the user's permissions with the new access token and makes them the session's user. */
  private loadUser(response: AuthResponse): Observable<SessionUser> {
    return this.api.get<MyPermissions>(authApi.permissions).pipe(
      map((access) => {
        const user = toSessionUser(response.user, access);
        this.current.set(user);
        return user;
      }),
    );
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
