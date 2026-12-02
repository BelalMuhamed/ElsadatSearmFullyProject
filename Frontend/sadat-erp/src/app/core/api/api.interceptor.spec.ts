import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { LOCALE_ID } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { firstValueFrom } from 'rxjs';
import { ApiClient } from './api-client';
import { apiInterceptor, codeForStatus, isApiUrl } from './api.interceptor';
import { ApiError, ClientErrorCodes, PagedResult } from './api.models';

describe('apiInterceptor + ApiClient', () => {
  let api: ApiClient;
  let http: HttpClient;
  let backend: HttpTestingController;

  function setUp(locale = 'ar'): void {
    TestBed.configureTestingModule({
      providers: [
        { provide: LOCALE_ID, useValue: locale },
        provideHttpClient(withInterceptors([apiInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    api = TestBed.inject(ApiClient);
    http = TestBed.inject(HttpClient);
    backend = TestBed.inject(HttpTestingController);
  }

  afterEach(() => backend.verify());

  async function failure(promise: Promise<unknown>): Promise<ApiError> {
    try {
      await promise;
    } catch (error) {
      expect(error).toBeInstanceOf(ApiError);
      return error as ApiError;
    }
    throw new Error('expected the call to fail');
  }

  it('returns the envelope data and sends the build language', async () => {
    setUp('en');
    const call = firstValueFrom(api.get<number>('notifications/unread-count'));
    const request = backend.expectOne('/api/notifications/unread-count');
    expect(request.request.headers.get('Accept-Language')).toBe('en');
    request.flush({ isSuccess: true, statusCode: 200, data: 7, message: null, code: null, errors: null, traceId: null });
    expect(await call).toBe(7);
  });

  it('leaves empty query values out of the URL', async () => {
    setUp();
    const page: PagedResult<string> = { items: ['a'], page: 2, pageSize: 20, totalCount: 21, totalPages: 2 };
    const call = firstValueFrom(api.get<PagedResult<string>>('/items', { page: 2, search: '', branch: null }));
    const request = backend.expectOne((r) => r.url === '/api/items');
    expect(request.request.params.keys()).toEqual(['page']);
    request.flush({ isSuccess: true, statusCode: 200, data: page });
    expect((await call).totalCount).toBe(21);
  });

  it('turns the server envelope into an ApiError with code, traceId and field errors', async () => {
    setUp();
    const call = firstValueFrom(api.post('auth/login', { email: 'x', password: '' }));
    backend.expectOne('/api/auth/login').flush(
      {
        isSuccess: false,
        statusCode: 400,
        code: 'Common.ValidationFailed',
        message: 'البيانات مش صحيحة',
        errors: { password: ['مطلوبة'] },
        traceId: '00-abc',
        data: null,
      },
      { status: 400, statusText: 'Bad Request' },
    );
    const error = await failure(call);
    expect(error.status).toBe(400);
    expect(error.code).toBe('Common.ValidationFailed');
    expect(error.message).toBe('البيانات مش صحيحة');
    expect(error.traceId).toBe('00-abc');
    expect(error.fieldErrors['password']).toEqual(['مطلوبة']);
  });

  it('uses the status when the body is not an envelope (gateway page)', async () => {
    setUp();
    const call = firstValueFrom(api.get('anything'));
    backend.expectOne('/api/anything').flush('<html>Bad Gateway</html>', { status: 502, statusText: 'Bad Gateway' });
    const error = await failure(call);
    expect(error.code).toBe('Common.ServerError');
    expect(error.message.length).toBeGreaterThan(0);
    expect(error.traceId).toBeNull();
  });

  it('marks an unreachable server as offline', async () => {
    setUp();
    const call = firstValueFrom(api.get('anything'));
    backend.expectOne('/api/anything').error(new ProgressEvent('error'), { status: 0 });
    const error = await failure(call);
    expect(error.offline).toBe(true);
    expect(error.code).toBe(ClientErrorCodes.offline);
  });

  it('reads the envelope of a failed file download (Blob body)', async () => {
    setUp();
    const call = firstValueFrom(http.get('/api/export', { responseType: 'blob' }));
    const body = JSON.stringify({ isSuccess: false, statusCode: 400, code: 'Export.TooManyRows', message: 'كتير', traceId: 't1' });
    backend.expectOne('/api/export').flush(new Blob([body], { type: 'application/json' }), {
      status: 400,
      statusText: 'Bad Request',
    });
    const error = await failure(call);
    expect(error.code).toBe('Export.TooManyRows');
    expect(error.traceId).toBe('t1');
  });

  it('does not touch requests to other hosts or assets', async () => {
    setUp();
    const call = firstValueFrom(http.get('/assets/logo.svg', { responseType: 'text' }));
    const request = backend.expectOne('/assets/logo.svg');
    expect(request.request.headers.has('Accept-Language')).toBe(false);
    request.flush('<svg/>');
    expect(await call).toBe('<svg/>');
  });

  it('matches API URLs and status codes like the backend', () => {
    expect(isApiUrl('/api/auth/login', '/api')).toBe(true);
    expect(isApiUrl('/apis/x', '/api')).toBe(false);
    expect(codeForStatus(401)).toBe('Common.Unauthorized');
    expect(codeForStatus(403)).toBe('Common.PermissionDenied');
    expect(codeForStatus(409)).toBe('Common.DataConflict');
    expect(codeForStatus(422)).toBe('Common.BadRequest');
    expect(codeForStatus(503)).toBe('Common.ServerError');
  });
});
