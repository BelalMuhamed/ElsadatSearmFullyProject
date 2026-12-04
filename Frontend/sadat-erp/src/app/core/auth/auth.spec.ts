import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, TestRequest, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ActivatedRouteSnapshot, Router, RouterStateSnapshot, UrlTree, provideRouter } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { apiInterceptor } from '../api/api.interceptor';
import { ApiError } from '../api/api.models';
import { AuthResponse } from './auth.models';
import { authGuard, guestGuard, permissionGuard } from './auth.guards';
import { authInterceptor } from './auth.interceptor';
import { AuthService, safeReturnUrl } from './auth.service';

function response(overrides: Partial<AuthResponse> = {}): AuthResponse {
  return {
    userName: 'محمد علي',
    userMail: 'm@example.com',
    accessToken: 'access-1',
    refreshToken: 'refresh-1',
    isSuperAdmin: false,
    permissions: ['Sales.Invoices.View'],
    accessTokenExpiresAt: '2026-12-02T10:05:00Z',
    mustChangePassword: false,
    ...overrides,
  };
}

function ok<T>(data: T): object {
  return { isSuccess: true, statusCode: 200, data };
}

describe('auth (FE-S2, D50 a)', () => {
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

  async function signIn(remember = true, overrides: Partial<AuthResponse> = {}): Promise<void> {
    const call = firstValueFrom(auth.login('  mohamed ', 'secret', remember));
    const request = backend.expectOne('/api/auth/login');
    expect(request.request.body).toEqual({ email: 'mohamed', password: 'secret' });
    expect(request.request.headers.has('Authorization')).toBe(false);
    request.flush(ok(response(overrides)));
    await call;
  }

  it('keeps the access token in memory and the refresh token where «افتكرني» says', async () => {
    await signIn(true);
    expect(auth.accessToken).toBe('access-1');
    expect(localStorage.getItem('sr.refresh')).toBe('refresh-1');
    expect(sessionStorage.getItem('sr.refresh')).toBeNull();
    expect(JSON.stringify(localStorage)).not.toContain('access-1');

    await signIn(false);
    expect(localStorage.getItem('sr.refresh')).toBeNull();
    expect(sessionStorage.getItem('sr.refresh')).toBe('refresh-1');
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

    const refresh = backend.expectOne('/api/auth/refresh');
    expect(refresh.request.body).toEqual({ token: 'refresh-1' });
    refresh.flush(ok(response({ accessToken: 'access-2', refreshToken: 'refresh-2' })));

    const retries = backend.match((r) => r.url === '/api/a' || r.url === '/api/b');
    expect(retries.length).toBe(2);
    for (const retry of retries) {
      expect(retry.request.headers.get('Authorization')).toBe('Bearer access-2');
      retry.flush(ok(1));
    }
    await Promise.all([first, second]);
    expect(localStorage.getItem('sr.refresh')).toBe('refresh-2');
  });

  it('ends the session when the server refuses the refresh, and keeps the page to return to', async () => {
    await signIn();
    vi.spyOn(router, 'url', 'get').mockReturnValue('/sales/invoices?page=2');
    const call = firstValueFrom(http.get<unknown>('/api/a'));
    unauthorized(backend.expectOne('/api/a'));
    backend
      .expectOne('/api/auth/refresh')
      .flush({ isSuccess: false, statusCode: 401, code: 'Auth.InvalidRefreshToken' }, { status: 401, statusText: 'x' });

    const error = await call.catch((e: unknown) => e);
    expect(error).toBeInstanceOf(ApiError);
    expect(auth.isSignedIn()).toBe(false);
    expect(localStorage.getItem('sr.refresh')).toBeNull();
    expect(router.navigate).toHaveBeenCalledWith(['/login'], { queryParams: { returnUrl: '/sales/invoices?page=2' } });
  });

  it('keeps the session when the refresh fails because the server is unreachable', async () => {
    await signIn();
    const call = firstValueFrom(http.get<unknown>('/api/a'));
    unauthorized(backend.expectOne('/api/a'));
    backend.expectOne('/api/auth/refresh').error(new ProgressEvent('error'), { status: 0 });
    await call.catch(() => undefined);
    expect(localStorage.getItem('sr.refresh')).toBe('refresh-1');
    expect(router.navigate).not.toHaveBeenCalled();
  });

  it('restores a remembered session at startup, and does nothing without one', async () => {
    await auth.restore();
    backend.expectNone('/api/auth/refresh');

    localStorage.setItem('sr.refresh', 'refresh-9');
    const restoring = auth.restore();
    backend.expectOne('/api/auth/refresh').flush(ok(response({ accessToken: 'access-9', refreshToken: 'refresh-10' })));
    await restoring;
    expect(auth.isSignedIn()).toBe(true);
    expect(auth.accessToken).toBe('access-9');
    expect(localStorage.getItem('sr.refresh')).toBe('refresh-10');
  });

  it('signs out on the server and here', async () => {
    await signIn();
    const out = firstValueFrom(auth.logout(), { defaultValue: undefined });
    const request = backend.expectOne('/api/auth/logout');
    expect(request.request.body).toEqual({ token: 'refresh-1' });
    expect(request.request.headers.get('Authorization')).toBe('Bearer access-1');
    request.flush(ok(null));
    await out;
    expect(auth.isSignedIn()).toBe(false);
    expect(localStorage.getItem('sr.refresh')).toBeNull();
    expect(router.navigateByUrl).toHaveBeenCalledWith('/login');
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
      expect(serialized(run(permissionGuard('Hr.Payroll.View')))).toBe(
        '/forbidden?page=' + encodeURIComponent('المرتبات'),
      );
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
