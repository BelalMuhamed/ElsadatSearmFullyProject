import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, TestRequest, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ActivatedRouteSnapshot, Router, RouterStateSnapshot, UrlTree, provideRouter } from '@angular/router';
import { Observable, firstValueFrom } from 'rxjs';
import { apiInterceptor } from '../api/api.interceptor';
import { ApiError } from '../api/api.models';
import { AuthResponse, MyPermissions } from './auth.models';
import { authGuard, guestGuard, permissionGuard } from './auth.guards';
import { authInterceptor } from './auth.interceptor';
import { AuthService, safeReturnUrl } from './auth.service';

function response(overrides: Partial<AuthResponse> = {}): AuthResponse {
  return {
    accessToken: 'access-1',
    accessTokenExpiresAt: '2026-12-02T10:05:00Z',
    refreshToken: null,
    mustChangePassword: false,
    user: { id: 'u-1', fullName: 'محمد علي', userName: 'mohamed', userType: 'Employee', isSuperAdmin: false, language: 'ar' },
    ...overrides,
  };
}

function access(overrides: Partial<MyPermissions> = {}): MyPermissions {
  return { isSuperAdmin: false, mustChangePassword: false, permissions: ['Sales.Invoices.View'], ...overrides };
}

function ok<T>(data: T): object {
  return { isSuccess: true, statusCode: 200, data };
}

describe('auth (M1-S3, D50 b, D3)', () => {
  let auth: AuthService;
  let http: HttpClient;
  let backend: HttpTestingController;
  let router: Router;

  beforeEach(() => {
    localStorage.clear();
    sessionStorage.clear();
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        provideHttpClient(withInterceptors([apiInterceptor, authInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    auth = TestBed.inject(AuthService);
    http = TestBed.inject(HttpClient);
    backend = TestBed.inject(HttpTestingController);
    router = TestBed.inject(Router);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);
    vi.spyOn(router, 'navigateByUrl').mockResolvedValue(true);
  });

  afterEach(() => {
    backend.verify();
    localStorage.clear();
    sessionStorage.clear();
  });

  async function signIn(remember = true, permissions: Partial<MyPermissions> = {}): Promise<void> {
    const call = firstValueFrom(auth.login('  mohamed ', 'secret', remember));
    const request = backend.expectOne('/api/auth/login');
    expect(request.request.body).toEqual({ identifier: 'mohamed', password: 'secret', rememberMe: remember, client: 'web' });
    expect(request.request.withCredentials).toBe(true);
    expect(request.request.headers.has('Authorization')).toBe(false);
    request.flush(ok(response()));
    await Promise.resolve();
    const me = backend.expectOne('/api/me/permissions');
    expect(me.request.headers.get('Authorization')).toBe('Bearer access-1');
    me.flush(ok(access(permissions)));
    await call;
  }

  /** Answers the refresh with a new access token, then the permissions call that follows it. */
  async function answerRefresh(accessToken: string): Promise<void> {
    const refresh = backend.expectOne('/api/auth/refresh');
    expect(refresh.request.body).toEqual({});
    expect(refresh.request.withCredentials).toBe(true);
    refresh.flush(ok(response({ accessToken })));
    await Promise.resolve();
    backend.expectOne('/api/me/permissions').flush(ok(access()));
    await Promise.resolve();
  }

  it('keeps the access token in memory and only a session marker in storage (the refresh token is a cookie)', async () => {
    localStorage.setItem('sr.refresh', 'old-token');
    TestBed.resetTestingModule();
    TestBed.configureTestingModule({
      providers: [provideRouter([]), provideHttpClient(withInterceptors([apiInterceptor, authInterceptor])), provideHttpClientTesting()],
    });
    auth = TestBed.inject(AuthService);
    backend = TestBed.inject(HttpTestingController);
    expect(localStorage.getItem('sr.refresh')).toBeNull();

    await signIn(true);
    expect(auth.accessToken).toBe('access-1');
    expect(localStorage.getItem('sr.session')).toBe('1');
    expect(sessionStorage.getItem('sr.session')).toBeNull();
    expect(JSON.stringify(localStorage)).not.toContain('access-1');

    await signIn(false);
    expect(localStorage.getItem('sr.session')).toBeNull();
    expect(sessionStorage.getItem('sr.session')).toBe('1');
  });

  it('checks permissions; no code means everyone (D51); Admin holds all', async () => {
    expect(auth.can(undefined)).toBe(false);
    await signIn();
    expect(auth.user()?.name).toBe('محمد علي');
    expect(auth.can('Sales.Invoices.View')).toBe(true);
    expect(auth.can('Hr.Payroll.View')).toBe(false);
    expect(auth.can(null)).toBe(true);

    await signIn(true, { isSuperAdmin: true, permissions: [] });
    expect(auth.user()?.isSuperAdmin).toBe(true);
    expect(auth.can('Hr.Payroll.View')).toBe(true);
  });

  it('sends the token, and on 401 refreshes once for all waiting calls, then repeats them', async () => {
    await signIn();
    const first = firstValueFrom(http.get<unknown>('/api/a'));
    const second = firstValueFrom(http.get<unknown>('/api/b'));
    const a = backend.expectOne('/api/a');
    const b = backend.expectOne('/api/b');
    expect(a.request.headers.get('Authorization')).toBe('Bearer access-1');
    unauthorized(a);
    unauthorized(b);

    await answerRefresh('access-2');

    const retries = backend.match((r) => r.url === '/api/a' || r.url === '/api/b');
    expect(retries.length).toBe(2);
    for (const retry of retries) {
      expect(retry.request.headers.get('Authorization')).toBe('Bearer access-2');
      retry.flush(ok(1));
    }
    await Promise.all([first, second]);
    expect(auth.accessToken).toBe('access-2');
  });

  it('ends the session when the server refuses the refresh, and keeps the page to return to', async () => {
    await signIn();
    vi.spyOn(router, 'url', 'get').mockReturnValue('/sales/invoices?page=2');
    const call = firstValueFrom(http.get<unknown>('/api/a'));
    unauthorized(backend.expectOne('/api/a'));
    backend
      .expectOne('/api/auth/refresh')
      .flush({ isSuccess: false, statusCode: 401, code: 'Auth.SessionExpired' }, { status: 401, statusText: 'x' });

    const error = await call.catch((e: unknown) => e);
    expect(error).toBeInstanceOf(ApiError);
    expect(auth.isSignedIn()).toBe(false);
    expect(localStorage.getItem('sr.session')).toBeNull();
    expect(router.navigate).toHaveBeenCalledWith(['/login'], { queryParams: { returnUrl: '/sales/invoices?page=2' } });
  });

  it('keeps the session when the refresh fails because the server is unreachable', async () => {
    await signIn();
    const call = firstValueFrom(http.get<unknown>('/api/a'));
    unauthorized(backend.expectOne('/api/a'));
    backend.expectOne('/api/auth/refresh').error(new ProgressEvent('error'), { status: 0 });
    await call.catch(() => undefined);
    expect(localStorage.getItem('sr.session')).toBe('1');
    expect(router.navigate).not.toHaveBeenCalled();
  });

  it('restores a remembered session at startup, and does nothing without one', async () => {
    await auth.restore();
    backend.expectNone('/api/auth/refresh');

    localStorage.setItem('sr.session', '1');
    const restoring = auth.restore();
    await answerRefresh('access-9');
    await restoring;
    expect(auth.isSignedIn()).toBe(true);
    expect(auth.accessToken).toBe('access-9');
    expect(auth.user()?.name).toBe('محمد علي');
  });

  it('a 401 on the permissions call right after the refresh ends the session instead of waiting on itself', async () => {
    localStorage.setItem('sr.session', '1');
    const restoring = auth.restore();
    backend.expectOne('/api/auth/refresh').flush(ok(response({ accessToken: 'access-9' })));
    await Promise.resolve();
    unauthorized(backend.expectOne('/api/me/permissions'));
    await restoring;
    backend.expectNone('/api/auth/refresh');
    expect(auth.isSignedIn()).toBe(false);
    expect(localStorage.getItem('sr.session')).toBeNull();
  });

  it('signs out on the server and here', async () => {
    await signIn();
    const out = firstValueFrom(auth.logout(), { defaultValue: undefined });
    const request = backend.expectOne('/api/auth/logout');
    expect(request.request.body).toEqual({});
    expect(request.request.withCredentials).toBe(true);
    expect(request.request.headers.get('Authorization')).toBe('Bearer access-1');
    request.flush(ok(null));
    await out;
    expect(auth.isSignedIn()).toBe(false);
    expect(localStorage.getItem('sr.session')).toBeNull();
    expect(router.navigateByUrl).toHaveBeenCalledWith('/login');
  });

  it.each([true, false])('changes the password, keeping «افتكرني» = %s, and lifts «must change» (D17)', async (remember) => {
    await signIn(remember, { mustChangePassword: true });
    const change = firstValueFrom(auth.changePassword('old', 'new-1'), { defaultValue: undefined });
    const request = backend.expectOne('/api/me/password');
    expect(request.request.method).toBe('PUT');
    expect(request.request.withCredentials).toBe(true);
    expect(request.request.body).toEqual({ currentPassword: 'old', newPassword: 'new-1', client: 'web', rememberMe: remember });
    request.flush(ok(response({ accessToken: 'access-2' })));
    await change;
    expect(auth.accessToken).toBe('access-2');
    expect(auth.user()?.mustChangePassword).toBe(false);
    expect((remember ? localStorage : sessionStorage).getItem('sr.session')).toBe('1');
  });

  it('leaves the session as it was when the current password is wrong', async () => {
    await signIn(true, { mustChangePassword: true });
    const change = firstValueFrom(auth.changePassword('bad', 'new-1')).catch((e: unknown) => e);
    backend
      .expectOne('/api/me/password')
      .flush({ isSuccess: false, statusCode: 400, code: 'Auth.WrongPassword' }, { status: 400, statusText: 'x' });
    expect(((await change) as ApiError).code).toBe('Auth.WrongPassword');
    expect(auth.accessToken).toBe('access-1');
    expect(auth.user()?.mustChangePassword).toBe(true);
  });

  it('asks for a temporary password without a token, and a refusal there never refreshes', async () => {
    await signIn();
    const call = firstValueFrom(auth.forgotPassword(' 0100 ')).catch((e: unknown) => e);
    const request = backend.expectOne('/api/auth/forgot-password');
    expect(request.request.body).toEqual({ identifier: '0100' });
    expect(request.request.headers.has('Authorization')).toBe(false);
    unauthorized(request);
    await call;
    backend.expectNone('/api/auth/refresh');
  });

  describe('guards', () => {
    const route = { data: { label: 'المرتبات' } } as unknown as ActivatedRouteSnapshot;
    const at = (url: string): RouterStateSnapshot => ({ url }) as RouterStateSnapshot;
    const run = (guard: typeof authGuard, url = '/sales') =>
      TestBed.runInInjectionContext(() => guard(route, at(url)));
    const serialized = (result: unknown): string => router.serializeUrl(result as UrlTree);

    it('sends a signed-out user to the login with the page to return to', () => {
      expect(serialized(run(authGuard, '/sales?x=1'))).toBe('/login?returnUrl=%2Fsales%3Fx%3D1');
      expect(run(guestGuard)).toBe(true);
    });

    it('lets a signed-in user in, but only to change the password when required (D17)', async () => {
      await signIn(true, { mustChangePassword: true });
      expect(serialized(run(authGuard))).toBe('/change-password');
      expect(run(authGuard, '/change-password')).toBe(true);
      expect(serialized(run(guestGuard))).toBe('/');
    });

    it('checks the page permission', async () => {
      await signIn();
      expect(run(permissionGuard('Sales.Invoices.View'))).toBe(true);
      expect(run(permissionGuard(undefined))).toBe(true);
    });

    it('reads the permissions again before refusing a page, so a new one opens it (D90)', async () => {
      await signIn();
      const granted = firstValueFrom(run(permissionGuard('Hr.Payroll.View')) as Observable<unknown>);
      backend.expectOne('/api/me/permissions').flush(ok(access({ permissions: ['Hr.Payroll.View'] })));
      expect(await granted).toBe(true);
      expect(auth.can('Hr.Payroll.View')).toBe(true);
    });

    it('refuses a page still not allowed, saying which one and what it needs', async () => {
      await signIn();
      const forbidden = { page: 'المرتبات', permission: 'Hr.Payroll.View', url: '/hr/payroll?x=1' };
      const refused = async (answer: (request: TestRequest) => void) => {
        const result = firstValueFrom(run(permissionGuard('Hr.Payroll.View'), '/hr/payroll?x=1') as Observable<UrlTree>);
        answer(backend.expectOne('/api/me/permissions'));
        return result;
      };
      const asked = await refused((request) => request.flush(ok(access())));
      expect(serialized(asked)).toMatch(/^\/forbidden\?/);
      expect(asked.queryParams).toEqual(forbidden);
      const offline = await refused((request) => request.error(new ProgressEvent('error'), { status: 0 }));
      expect(offline.queryParams).toEqual(forbidden);
    });
  });

  it('only returns to pages inside the app', () => {
    expect(safeReturnUrl('/sales/invoices?x=1')).toBe('/sales/invoices?x=1');
    expect(safeReturnUrl('https://evil.example')).toBe('/');
    expect(safeReturnUrl('//evil.example')).toBe('/');
    expect(safeReturnUrl('/\\evil.example')).toBe('/');
    expect(safeReturnUrl('/login?returnUrl=/x')).toBe('/');
    expect(safeReturnUrl(null)).toBe('/');
  });
});

function unauthorized(request: TestRequest): void {
  request.flush({ isSuccess: false, statusCode: 401, code: 'Common.Unauthorized' }, { status: 401, statusText: 'Unauthorized' });
}
