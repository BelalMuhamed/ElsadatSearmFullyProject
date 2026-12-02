import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Observable, catchError, from, of, switchMap, throwError } from 'rxjs';
import { LanguageService } from '../i18n/language.service';
import { API_BASE_URL } from './api-client';
import { ApiError, ClientErrorCodes } from './api.models';

/**
 * Every API call (FE-S2): sends `Accept-Language` so the server answers in the interface language,
 * and turns any failure into an `ApiError` — the server's envelope when there is one (D22), a
 * general code and message otherwise. Requests to other hosts pass through untouched.
 *
 * Registered first (outermost), so the auth interceptor inside it still sees the raw 401.
 */
export const apiInterceptor: HttpInterceptorFn = (request, next) => {
  const baseUrl = inject(API_BASE_URL);
  if (!isApiUrl(request.url, baseUrl)) {
    return next(request);
  }
  const language = inject(LanguageService).acceptLanguage;
  return next(request.clone({ setHeaders: { 'Accept-Language': language } })).pipe(
    catchError((error: unknown) => toApiError(error).pipe(switchMap((apiError) => throwError(() => apiError)))),
  );
};

/** True when `url` goes to the API (`/api` or `/api/...`), not to another host or asset. */
export function isApiUrl(url: string, baseUrl: string): boolean {
  return url === baseUrl || url.startsWith(`${baseUrl}/`);
}

/** The `ApiError` for anything a request can fail with. */
export function toApiError(error: unknown): Observable<ApiError> {
  if (error instanceof ApiError) {
    return of(error);
  }
  if (!(error instanceof HttpErrorResponse)) {
    return of(new ApiError(-1, ClientErrorCodes.unexpected, generalMessage(500)));
  }
  if (error.status === 0) {
    return of(new ApiError(0, ClientErrorCodes.offline, offlineMessage()));
  }
  // A file request (export, print) gets its error body as a Blob: read it as text first.
  if (error.error instanceof Blob) {
    return from(error.error.text().then((text) => fromBody(error.status, parseJson(text))));
  }
  return of(fromBody(error.status, typeof error.error === 'string' ? parseJson(error.error) : error.error));
}

function fromBody(status: number, body: unknown): ApiError {
  if (isEnvelope(body)) {
    return new ApiError(
      status,
      body.code ?? codeForStatus(status),
      body.message || generalMessage(status),
      body.traceId ?? null,
      body.errors ?? {},
    );
  }
  // No envelope (a proxy or gateway page, an empty body): the status decides.
  return new ApiError(status, codeForStatus(status), generalMessage(status));
}

interface EnvelopeLike {
  readonly isSuccess: false;
  readonly code?: string | null;
  readonly message?: string | null;
  readonly traceId?: string | null;
  readonly errors?: Record<string, string[]> | null;
}

function isEnvelope(body: unknown): body is EnvelopeLike {
  return typeof body === 'object' && body !== null && (body as { isSuccess?: unknown }).isSuccess === false;
}

function parseJson(text: string): unknown {
  try {
    return JSON.parse(text);
  } catch {
    return null;
  }
}

/** Same mapping as the backend's `ErrorCodes.FromStatus` (D22). */
export function codeForStatus(status: number): string {
  switch (status) {
    case 401:
      return 'Common.Unauthorized';
    case 403:
      return 'Common.PermissionDenied';
    case 404:
      return 'Common.NotFound';
    case 405:
      return 'Common.MethodNotAllowed';
    case 409:
      return 'Common.DataConflict';
    case 415:
      return 'Common.UnsupportedMediaType';
    case 429:
      return 'Common.TooManyRequests';
    default:
      return status >= 500 ? 'Common.ServerError' : 'Common.BadRequest';
  }
}

function offlineMessage(): string {
  return $localize`:@@api.offline:مفيش اتصال بالسيرفر. اتأكد من النت وجرّب تاني.`;
}

/** The message for a failure the server did not explain, by HTTP status (also used for client bugs). */
export function generalMessage(status: number): string {
  if (status === 401) {
    return $localize`:@@api.unauthorized:لازم تسجّل الدخول تاني.`;
  }
  if (status === 403) {
    return $localize`:@@api.forbidden:مش معاك صلاحية للعملية دي.`;
  }
  if (status === 404) {
    return $localize`:@@api.notFound:الحاجة اللي بتدور عليها مش موجودة.`;
  }
  if (status >= 500) {
    return $localize`:@@api.serverError:حصلت مشكلة في السيرفر. جرّب تاني بعد شوية.`;
  }
  return $localize`:@@api.badRequest:الطلب ده مينفعش يتنفذ.`;
}
